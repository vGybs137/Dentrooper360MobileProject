namespace Dentrooper360SyncService.Sync.Scheduling;

/// <summary>
/// Queues on-demand sync requests and can wake the scheduler wait loop.
/// </summary>
public sealed class ManualSyncQueue
{
    private readonly object _gate = new();
    private readonly Queue<string> _pending = new();
    private readonly HashSet<string> _pendingSet = new(StringComparer.OrdinalIgnoreCase);
    private TaskCompletionSource _signal = NewSignal();

    public void Enqueue(string customerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        lock (_gate)
        {
            if (_pendingSet.Add(customerId))
            {
                _pending.Enqueue(customerId);
            }

            _signal.TrySetResult();
        }
    }

    public IReadOnlyList<string> Drain()
    {
        lock (_gate)
        {
            if (_pending.Count == 0)
            {
                return [];
            }

            var items = _pending.ToArray();
            _pending.Clear();
            _pendingSet.Clear();
            _signal = NewSignal();
            return items;
        }
    }

    public async Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        Task wait;
        lock (_gate)
        {
            if (_pending.Count > 0)
            {
                return;
            }

            wait = _signal.Task;
        }

        using var delayCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var delayTask = Task.Delay(timeout, delayCancellation.Token);
        var completed = await Task.WhenAny(wait, delayTask).ConfigureAwait(false);
        if (completed == wait)
        {
            await delayCancellation.CancelAsync().ConfigureAwait(false);
            return;
        }

        await delayTask.ConfigureAwait(false);
    }

    private static TaskCompletionSource NewSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
