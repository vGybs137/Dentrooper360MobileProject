using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Tenant;

/// <summary>
/// Execution-scoped resources for one tenant sync run.
/// </summary>
public sealed record TenantRuntime(
    TenantRegistration Registration,
    TenantClinicSettings Clinic,
    CoreDatabase Database,
    ICoreAuthSessionService AuthSession);
