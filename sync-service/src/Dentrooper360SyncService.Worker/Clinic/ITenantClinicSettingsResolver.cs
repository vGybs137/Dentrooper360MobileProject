using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Clinic;

public interface ITenantClinicSettingsResolver
{
    TenantClinicSettings Resolve(TenantRegistration tenant);
}
