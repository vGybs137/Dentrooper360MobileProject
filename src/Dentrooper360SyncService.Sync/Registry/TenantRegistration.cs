using Dentrooper360SyncService.Sync.Tenant;

namespace Dentrooper360SyncService.Sync.Registry;

/// <summary>
/// Immutable snapshot of one tenant's non-secret configuration.
/// Secrets remain in the tenant <see cref="ConfigDirectory"/> and are loaded by resource factories.
/// </summary>
public sealed record TenantRegistration(
    string CustomerId,
    string TenantCode,
    bool Enabled,
    string ConfigDirectory,
    string Server,
    string Database,
    string RuntimeSqlLogin,
    string? ClinicApiUrl = null)
{
    /// <summary>
    /// Customer id used when an on-premise install has no clinic customer id yet.
    /// License validation supplies the real id at sync time.
    /// </summary>
    public const string OnPremiseProvisionalCustomerId = "on-premise";

    public bool HasDatabaseConfiguration =>
        !string.IsNullOrWhiteSpace(Server)
        && !string.IsNullOrWhiteSpace(Database)
        && !string.IsNullOrWhiteSpace(RuntimeSqlLogin);

    public TenantSyncContext ToSyncContext() =>
        TenantSyncContext.ForTenant(CustomerId, TenantCode);
}

