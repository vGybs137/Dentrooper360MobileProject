using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Sync.ManagementIpc;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Worker.Management;

/// <summary>
/// Local named-pipe endpoint for the Management GUI (status, manual sync, settings, caches).
/// </summary>
public sealed class ManagementIpcHostedService(
    ISyncStatusStore statusStore,
    ManualSyncQueue manualSync,
    SchedulerRuntimeSettings runtimeSettings,
    HostSchedulerSettingsApplier settingsApplier,
    TenantResourceCacheInvalidator cacheInvalidator,
    ITenantRegistry tenantRegistry,
    ILogger<ManagementIpcHostedService> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private static readonly TimeSpan RequestReadTimeout = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Management IPC listening on named pipe {PipeName}.",
            ManagementIpcProtocol.PipeName);

        var inFlight = new List<Task>();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                inFlight.RemoveAll(task => task.IsCompleted);
                var server = CreateServer();
                try
                {
                    await server.WaitForConnectionAsync(stoppingToken);
                }
                catch
                {
                    await server.DisposeAsync();
                    throw;
                }

                inFlight.Add(HandleConnectedClientAsync(server, stoppingToken));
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

        try
        {
            await Task.WhenAll(inFlight);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogDebug(exception, "Management IPC drained with errors during shutdown.");
        }
    }

    private async Task HandleConnectedClientAsync(NamedPipeServerStream server, CancellationToken cancellationToken)
    {
        await using (server)
        {
            try
            {
                await HandleConnectionAsync(server, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception exception) when (IsClientDisconnect(exception))
            {
                // Manager closed/timed out before the response flush finished — expected, not a service fault.
                logger.LogDebug(exception, "Management IPC client disconnected.");
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Management IPC request failed.");
            }
        }
    }

    private async Task HandleConnectionAsync(NamedPipeServerStream server, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(server, Utf8NoBom, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
        var writer = new StreamWriter(server, Utf8NoBom, bufferSize: 1024, leaveOpen: true)
        {
            AutoFlush = true,
        };

        try
        {
            using var readCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            readCts.CancelAfter(RequestReadTimeout);
            // ReadLineAsync often ignores cancellation until the pipe is closed.
            using var abortRead = readCts.Token.Register(static void (object? state) =>
            {
                var pipe = (NamedPipeServerStream)state!;
                ThreadPool.QueueUserWorkItem(static void (object? streamState) =>
                {
                    try
                    {
                        ((NamedPipeServerStream)streamState!).Dispose();
                    }
                    catch (Exception ex) when (ex is IOException or ObjectDisposedException)
                    {
                    }
                }, pipe);
            }, server);
            string? line;
            try
            {
                line = await reader.ReadLineAsync(readCts.Token);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested
                && (exception is OperationCanceledException or IOException or ObjectDisposedException))
            {
                // A client that connects and never sends must not hold a pipe instance.
                logger.LogDebug(
                    "Management IPC client sent no request within {TimeoutSeconds}s.",
                    RequestReadTimeout.TotalSeconds);
                return;
            }
            finally
            {
                abortRead.Dispose();
            }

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

            var response = await DispatchAsync(request, cancellationToken);
            await WriteAsync(writer, response, cancellationToken);
        }
        finally
        {
            // Dispose may flush; ignore broken-pipe if the Manager already closed.
            try
            {
                writer.Dispose();
            }
            catch (Exception exception) when (IsClientDisconnect(exception))
            {
            }
        }
    }

    private async Task<ManagementIpcResponse> DispatchAsync(
        ManagementIpcRequest request,
        CancellationToken cancellationToken)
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
            tenantRegistry.Reload();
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
            tenantRegistry.Reload();
            await cacheInvalidator.InvalidateAsync(request.CustomerId, cancellationToken);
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
        // NamedPipeServerStreamAcl.Create requires the creating identity on the DACL.
        // Under the Windows service that is NT SERVICE\Dentrooper360SyncService, not LocalSystem.
        using (var identity = WindowsIdentity.GetCurrent())
        {
            if (identity.User is not null)
            {
                security.AddAccessRule(new PipeAccessRule(
                    identity.User,
                    PipeAccessRights.FullControl,
                    AccessControlType.Allow));
            }
        }

        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));

        // More than one instance so a second Manager call does not block forever while the
        // previous connection is still being handled (single-instance WaitNamedPipe hang).
        return NamedPipeServerStreamAcl.Create(
            ManagementIpcProtocol.PipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 4,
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

    private static bool IsClientDisconnect(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is IOException io
                && (io.Message.Contains("Pipe is broken", StringComparison.OrdinalIgnoreCase)
                    || io.Message.Contains("pipe has been ended", StringComparison.OrdinalIgnoreCase)
                    || io.Message.Contains("pipe is being closed", StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            if (current is ObjectDisposedException)
            {
                return true;
            }
        }

        return false;
    }
}
