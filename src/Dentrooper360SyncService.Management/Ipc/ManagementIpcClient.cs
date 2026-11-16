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

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private readonly string _pipeName;
    private readonly TimeSpan _connectTimeout;
    private readonly TimeSpan _operationTimeout;

    public ManagementIpcClient(
        string pipeName = ManagementIpcProtocol.PipeName,
        TimeSpan? connectTimeout = null,
        TimeSpan? operationTimeout = null)
    {
        _pipeName = string.IsNullOrWhiteSpace(pipeName)
            ? ManagementIpcProtocol.PipeName
            : pipeName;
        _connectTimeout = connectTimeout ?? TimeSpan.FromSeconds(3);
        _operationTimeout = operationTimeout ?? _connectTimeout + TimeSpan.FromSeconds(5);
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

        var client = new NamedPipeClientStream(
            ".",
            _pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous);
        using var opCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        opCts.CancelAfter(_operationTimeout);
        // Cancelling the read token does not unblock a pipe that has already started reading.
        // Closing the client from the thread pool releases that read without deadlocking the caller.
        using var abortOnCancel = opCts.Token.Register(static void (object? state) =>
        {
            var stream = (NamedPipeClientStream)state!;
            ThreadPool.QueueUserWorkItem(static void (object? streamState) =>
            {
                try
                {
                    ((NamedPipeClientStream)streamState!).Dispose();
                }
                catch (Exception ex) when (ex is IOException or ObjectDisposedException)
                {
                }
            }, stream);
        }, client);

        StreamWriter? writer = null;
        StreamReader? reader = null;
        try
        {
            // ConnectAsync(CancellationToken) alone uses an infinite WaitNamedPipe wait that can
            // ignore cancel when every server instance is busy. The millisecond overload does not.
            var timeoutMs = (int)Math.Clamp(_connectTimeout.TotalMilliseconds, 1, int.MaxValue);
            try
            {
                await client.ConnectAsync(timeoutMs, opCts.Token).ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new InvalidOperationException(
                    $"Access to the Sync Service management pipe '{_pipeName}' was denied. Run the Manager elevated.",
                    ex);
            }
            catch (Exception ex) when (IsOurTimeout(ex, cancellationToken, opCts.Token))
            {
                throw PipeTimeout();
            }

            writer = new StreamWriter(client, Utf8NoBom, bufferSize: 1024, leaveOpen: true)
            {
                AutoFlush = true,
            };
            reader = new StreamReader(client, Utf8NoBom, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);

            try
            {
                await writer.WriteLineAsync(JsonSerializer.Serialize(request, JsonOptions).AsMemory(), opCts.Token).ConfigureAwait(false);
                var line = await reader.ReadLineAsync(opCts.Token).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(line))
                {
                    throw new InvalidOperationException("The Sync Service returned an empty management response.");
                }

                return JsonSerializer.Deserialize<ManagementIpcResponse>(line, JsonOptions)
                    ?? throw new InvalidOperationException("The Sync Service returned an invalid management response.");
            }
            catch (Exception ex) when (IsOurTimeout(ex, cancellationToken, opCts.Token))
            {
                throw PipeTimeout();
            }
        }
        finally
        {
            abortOnCancel.Dispose();
            try
            {
                writer?.Dispose();
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
            }

            reader?.Dispose();
            try
            {
                await client.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
            }
        }
    }

    private TimeoutException PipeTimeout() =>
        new($"Could not connect to the Sync Service management pipe '{_pipeName}'. Is the service running?");

    private static bool IsOurTimeout(Exception exception, CancellationToken callerToken, CancellationToken operationToken)
    {
        if (callerToken.IsCancellationRequested)
        {
            return false;
        }

        if (exception is TimeoutException)
        {
            return true;
        }

        return operationToken.IsCancellationRequested
            && exception is OperationCanceledException or IOException or ObjectDisposedException;
    }
}
