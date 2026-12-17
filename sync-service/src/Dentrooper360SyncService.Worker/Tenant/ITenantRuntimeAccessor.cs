namespace Dentrooper360SyncService.Worker.Tenant;

public interface ITenantRuntimeAccessor
{
    TenantRuntime? Current { get; }

    IDisposable Begin(TenantRuntime runtime);
}
