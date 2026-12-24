namespace Clinic.Application.Security;

/// <summary>
/// Canonical JWT claim names for the security module.
/// </summary>
public static class SecurityClaimTypes
{
    public const string CustomerId = "customer_id";

    public const string ProductId = "product_id";

    public const string TokenKind = "token_kind";

    public const string PersonId = "person_id";

    public const string SyncScope = "sync_scope";

    public const string ScopeVersion = "scope_version";

    /// <summary>Cross-clinic account identity (multi-clinic memberships).</summary>
    public const string AccountId = "account_id";

    /// <summary>Normalized role name (e.g. PROVIDER).</summary>
    public const string Role = "role";

    /// <summary>Paired device id.</summary>
    public const string DeviceId = "device_id";

    /// <summary>Device registration (pairing) id.</summary>
    public const string RegistrationId = "reg_id";

    /// <summary>Optional Core installation identifier.</summary>
    public const string InstallationId = "installation_id";

    /// <summary>Server session / refresh-family id.</summary>
    public const string SessionId = "sid";
}
