namespace Dentrooper360SyncService.Sync.Concurrency;

public sealed class TenantExecutionLock
{
    private readonly Dictionary<string, SemaphoreSlim> _locks = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _gate = new();

    public bool TryAcquire(string customerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        SemaphoreSlim semaphore;
        lock (_gate)
        {
            if (!_locks.TryGetValue(customerId, out semaphore!))
            {
                semaphore = new SemaphoreSlim(1, 1);
                _locks[customerId] = semaphore;
            }
        }

        return semaphore.Wait(TimeSpan.Zero);
    }

    public void Release(string customerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        SemaphoreSlim? semaphore;
        lock (_gate)
        {
            _locks.TryGetValue(customerId, out semaphore);
        }

        semaphore?.Release();
    }
}
