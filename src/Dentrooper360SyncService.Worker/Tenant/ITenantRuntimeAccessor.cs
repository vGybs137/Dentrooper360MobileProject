namespace Dentrooper360SyncService.Tenant;

public interface ITenantRuntimeAccessor
{
    TenantRuntime? Current { get; }

    IDisposable Begin(TenantRuntime runtime);
}
