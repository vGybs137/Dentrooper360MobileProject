using Clinic.Application.Security;

namespace Clinic.Application.Auth;

/// <summary>
/// Legacy claim names. Prefer <see cref="SecurityClaimTypes"/>.
/// </summary>
[Obsolete("Use Clinic.Application.Security.SecurityClaimTypes")]
public static class AuthClaimTypes
{
    public const string CustomerId = SecurityClaimTypes.CustomerId;

    public const string PersonId = SecurityClaimTypes.PersonId;

    public const string SyncScope = SecurityClaimTypes.SyncScope;

    public const string ScopeVersion = SecurityClaimTypes.ScopeVersion;
}
