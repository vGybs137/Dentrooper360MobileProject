using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Clinic;

public interface ITenantClinicSettingsResolver
{
    TenantClinicSettings Resolve(TenantRegistration tenant);
}
