namespace Dentrooper360SyncService.Sync.Scheduling;

/// <summary>
/// Mutable scheduler knobs that can be updated while the service is running.
/// </summary>
public sealed class SchedulerRuntimeSettings
{
    private readonly object _gate = new();
    private TimeSpan _interval = MultiTenantSyncScheduler.DefaultInterval;
    private int _maxConcurrentTenants = MultiTenantSyncScheduler.DefaultMaxConcurrentTenants;

    public TimeSpan Interval
    {
        get
        {
            lock (_gate)
            {
                return _interval;
            }
        }
        set
        {
            if (value <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Interval must be positive.");
            }

            lock (_gate)
            {
                _interval = value;
            }
        }
    }

    public int MaxConcurrentTenants
    {
        get
        {
            lock (_gate)
            {
                return _maxConcurrentTenants;
            }
        }
        set
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Max concurrent tenants must be at least 1.");
            }

            lock (_gate)
            {
                _maxConcurrentTenants = value;
            }
        }
    }

    public void Apply(TimeSpan interval, int maxConcurrentTenants)
    {
        Interval = interval;
        MaxConcurrentTenants = maxConcurrentTenants;
    }
}
