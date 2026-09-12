namespace Clinic.Application.Security;

/// <summary>
/// Canonical JWT claim names for the security module.
/// Later phases add account/role/device/session without another rename.
/// </summary>
public static class SecurityClaimTypes
{
    public const string CustomerId = "customer_id";

    public const string PersonId = "person_id";

    public const string SyncScope = "sync_scope";

    public const string ScopeVersion = "scope_version";

    /// <summary>Cross-clinic account identity (multi-clinic memberships).</summary>
    public const string AccountId = "account_id";

    /// <summary>Normalized role name (e.g. PROVIDER). Reserved for Phase 1+.</summary>
    public const string Role = "role";

    /// <summary>Paired device id. Reserved for Phase 1+.</summary>
    public const string DeviceId = "device_id";

    /// <summary>Server session / refresh-family id. Reserved for Phase 1+.</summary>
    public const string SessionId = "sid";
}
