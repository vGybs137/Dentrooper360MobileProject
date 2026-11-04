using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Tenant;

/// <summary>
/// Execution-scoped resources for one tenant sync run.
/// </summary>
public sealed record TenantRuntime(
    TenantRegistration Registration,
    TenantClinicSettings Clinic,
    CoreDatabase Database,
    ICoreAuthSessionService AuthSession);
