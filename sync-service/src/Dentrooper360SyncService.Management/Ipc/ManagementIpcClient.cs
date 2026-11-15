using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Sync.ManagementIpc;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Management.Ipc;

public sealed class ManagementIpcClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly string _pipeName;
    private readonly TimeSpan _connectTimeout;

    public ManagementIpcClient(
        string pipeName = ManagementIpcProtocol.PipeName,
        TimeSpan? connectTimeout = null)
    {
        _pipeName = string.IsNullOrWhiteSpace(pipeName)
            ? ManagementIpcProtocol.PipeName
            : pipeName;
        _connectTimeout = connectTimeout ?? TimeSpan.FromSeconds(3);
    }

    public async Task<SyncStatusSnapshot> GetStatusAsync(
        int historyLimit = 50,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(
            new ManagementIpcRequest
            {
                Kind = ManagementIpcProtocol.KindGetStatus,
                HistoryLimit = historyLimit,
            },
            cancellationToken);

        if (!response.Ok || response.Status is null)
        {
            throw new InvalidOperationException(response.Error ?? "Status response was empty.");
        }

        return response.Status;
    }

    public async Task<string> TriggerSyncAsync(string customerId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        var response = await SendAsync(
            new ManagementIpcRequest
            {
                Kind = ManagementIpcProtocol.KindTriggerSync,
                CustomerId = customerId.Trim(),
            },
            cancellationToken);

        if (!response.Ok)
        {
            throw new InvalidOperationException(response.Error ?? "TriggerSync failed.");
        }

        return response.Message ?? "Queued.";
    }

    public async Task<ManagementIpcResponse> ReloadHostSettingsAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(
            new ManagementIpcRequest { Kind = ManagementIpcProtocol.KindReloadHostSettings },
            cancellationToken);
        if (!response.Ok)
        {
            throw new InvalidOperationException(response.Error ?? "ReloadHostSettings failed.");
        }

        return response;
    }

    public async Task<string> InvalidateCachesAsync(
        string? customerId = null,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(
            new ManagementIpcRequest
            {
                Kind = ManagementIpcProtocol.KindInvalidateCaches,
                CustomerId = string.IsNullOrWhiteSpace(customerId) ? null : customerId.Trim(),
            },
            cancellationToken);
        if (!response.Ok)
        {
            throw new InvalidOperationException(response.Error ?? "InvalidateCaches failed.");
        }

        return response.Message ?? "Invalidated.";
    }

    public async Task<ManagementIpcResponse> SendAsync(
        ManagementIpcRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var client = new NamedPipeClientStream(
            ".",
            _pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous);

        using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        connectCts.CancelAfter(_connectTimeout);
        try
        {
            await client.ConnectAsync(connectCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"Could not connect to the Sync Service management pipe '{_pipeName}'. Is the service running?");
        }

        await using var writer = new StreamWriter(client, Encoding.UTF8, bufferSize: 1024, leaveOpen: true)
        {
            AutoFlush = true,
        };
        using var reader = new StreamReader(client, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);

        await writer.WriteLineAsync(JsonSerializer.Serialize(request, JsonOptions).AsMemory(), cancellationToken);
        var line = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(line))
        {
            throw new InvalidOperationException("The Sync Service returned an empty management response.");
        }

        return JsonSerializer.Deserialize<ManagementIpcResponse>(line, JsonOptions)
            ?? throw new InvalidOperationException("The Sync Service returned an invalid management response.");
    }
}
