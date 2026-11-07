using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Sync.ManagementIpc;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Ipc;

/// <summary>
/// Local named-pipe endpoint for the Management GUI (status, manual sync, settings, caches).
/// </summary>
public sealed class ManagementIpcHostedService(
    ISyncStatusStore statusStore,
    ManualSyncQueue manualSync,
    SchedulerRuntimeSettings runtimeSettings,
    HostSchedulerSettingsApplier settingsApplier,
    TenantResourceCacheInvalidator cacheInvalidator,
    ILogger<ManagementIpcHostedService> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Management IPC listening on named pipe {PipeName}.",
            ManagementIpcProtocol.PipeName);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var server = CreateServer();
                await server.WaitForConnectionAsync(stoppingToken);
                await HandleConnectionAsync(server, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Management IPC connection failed.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task HandleConnectionAsync(NamedPipeServerStream server, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(server, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
        await using var writer = new StreamWriter(server, Encoding.UTF8, bufferSize: 1024, leaveOpen: true)
        {
            AutoFlush = true,
        };

        var line = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(line))
        {
            await WriteAsync(writer, Fail("Empty request."), cancellationToken);
            return;
        }

        ManagementIpcRequest request;
        try
        {
            request = JsonSerializer.Deserialize<ManagementIpcRequest>(line, JsonOptions)
                ?? throw new JsonException("Request was null.");
        }
        catch (JsonException exception)
        {
            await WriteAsync(writer, Fail("Invalid JSON request: " + exception.Message), cancellationToken);
            return;
        }

        var response = Dispatch(request);
        await WriteAsync(writer, response, cancellationToken);
    }

    private ManagementIpcResponse Dispatch(ManagementIpcRequest request)
    {
        if (string.Equals(request.Kind, ManagementIpcProtocol.KindGetStatus, StringComparison.OrdinalIgnoreCase))
        {
            var limit = request.HistoryLimit is int value and > 0 ? value : 50;
            return new ManagementIpcResponse
            {
                Ok = true,
                Status = statusStore.GetSnapshot(limit),
                SyncIntervalSeconds = (int)Math.Round(runtimeSettings.Interval.TotalSeconds),
                MaxConcurrentTenants = runtimeSettings.MaxConcurrentTenants,
            };
        }

        if (string.Equals(request.Kind, ManagementIpcProtocol.KindTriggerSync, StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(request.CustomerId))
            {
                return Fail("CustomerId is required for TriggerSync.");
            }

            manualSync.Enqueue(request.CustomerId.Trim());
            return new ManagementIpcResponse
            {
                Ok = true,
                Message = $"Manual sync queued for {request.CustomerId.Trim()}.",
            };
        }

        if (string.Equals(request.Kind, ManagementIpcProtocol.KindReloadHostSettings, StringComparison.OrdinalIgnoreCase))
        {
            settingsApplier.ReloadFromDisk();
            return new ManagementIpcResponse
            {
                Ok = true,
                Message = "Host scheduler settings reloaded.",
                SyncIntervalSeconds = (int)Math.Round(runtimeSettings.Interval.TotalSeconds),
                MaxConcurrentTenants = runtimeSettings.MaxConcurrentTenants,
            };
        }

        if (string.Equals(request.Kind, ManagementIpcProtocol.KindInvalidateCaches, StringComparison.OrdinalIgnoreCase))
        {
            cacheInvalidator.Invalidate(request.CustomerId);
            return new ManagementIpcResponse
            {
                Ok = true,
                Message = string.IsNullOrWhiteSpace(request.CustomerId)
                    ? "All tenant caches invalidated."
                    : $"Caches invalidated for {request.CustomerId.Trim()}.",
            };
        }

        return Fail($"Unknown request kind '{request.Kind}'.");
    }

    private static NamedPipeServerStream CreateServer()
    {
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));

        return NamedPipeServerStreamAcl.Create(
            ManagementIpcProtocol.PipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            inBufferSize: 0,
            outBufferSize: 0,
            security);
    }

    private static ManagementIpcResponse Fail(string error) =>
        new() { Ok = false, Error = error };

    private static Task WriteAsync(
        StreamWriter writer,
        ManagementIpcResponse response,
        CancellationToken cancellationToken) =>
        writer.WriteLineAsync(JsonSerializer.Serialize(response, JsonOptions).AsMemory(), cancellationToken);
}
