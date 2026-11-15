namespace Dentrooper360SyncService.Sync.Scheduling;

/// <summary>
/// Limits concurrent work using a dynamically readable maximum.
/// </summary>
public sealed class DynamicConcurrencyGate(Func<int> limitProvider)
{
    private readonly object _gate = new();
    private readonly Queue<TaskCompletionSource> _waiters = new();
    private int _current;

    public async Task WaitAsync(CancellationToken cancellationToken)
    {
        TaskCompletionSource? waiter;
        lock (_gate)
        {
            var limit = Math.Max(1, limitProvider());
            if (_current < limit)
            {
                _current++;
                return;
            }

            waiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Enqueue(waiter);
        }

        await using (cancellationToken.Register(static state =>
        {
            ((TaskCompletionSource)state!).TrySetCanceled();
        }, waiter))
        {
            // When signaled by Release, the slot has already been transferred.
            await waiter.Task.ConfigureAwait(false);
        }
    }

    public void Release()
    {
        TaskCompletionSource? next = null;
        lock (_gate)
        {
            while (_waiters.Count > 0)
            {
                var candidate = _waiters.Dequeue();
                if (candidate.Task.IsCompleted)
                {
                    continue;
                }

                next = candidate;
                break;
            }

            if (next is null)
            {
                if (_current > 0)
                {
                    _current--;
                }
            }
            // else: keep _current unchanged; ownership moves to the waiting task.
        }

        next?.TrySetResult();
    }
}
