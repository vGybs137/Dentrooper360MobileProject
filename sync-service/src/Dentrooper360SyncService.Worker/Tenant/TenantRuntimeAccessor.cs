namespace Dentrooper360SyncService.Worker.Tenant;

public sealed class TenantRuntimeAccessor : ITenantRuntimeAccessor
{
    private static readonly AsyncLocal<TenantRuntime?> CurrentRuntime = new();

    public TenantRuntime? Current => CurrentRuntime.Value;

    public IDisposable Begin(TenantRuntime runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime);

        var prior = CurrentRuntime.Value;
        CurrentRuntime.Value = runtime;
        return new Revert(prior);
    }

    private sealed class Revert(TenantRuntime? prior) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentRuntime.Value = prior;
        }
    }
}
