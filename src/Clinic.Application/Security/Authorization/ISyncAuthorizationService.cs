using System.Security.Claims;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Single authorization policy hook for sync and (later) fine-grained permissions.
/// Call sites should depend on this interface so RBAC expansions do not require
/// another auth rewrite.
/// </summary>
public interface ISyncAuthorizationService
{
    /// <summary>
    /// Decide whether a mobile pull/push may proceed.
    /// <paramref name="lastPulledAt"/> is ignored for auth (kept for call-site stability).
    /// </summary>
    SyncAuthorizationDecision EvaluateMobileSync(
        ClaimsPrincipal principal,
        Guid? bodyCustomerId,
        long? lastPulledAt);

    bool IsCoreSyncAllowed(string? apiKey, Guid customerId);

    /// <summary>
    /// Future permission checks. Phase 8 has no permission catalog — returns true
    /// for authenticated principals so callers can adopt the hook early.
    /// </summary>
    bool IsPermissionAllowed(ClaimsPrincipal principal, string permissionCode);
}
