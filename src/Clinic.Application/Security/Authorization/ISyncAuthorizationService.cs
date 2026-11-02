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

    /// <summary>
    /// Decide whether a core (desktop) pull/push/ack may proceed.
    /// Requires a core JWT whose <c>customer_id</c> matches the body.
    /// </summary>
    SyncAuthorizationDecision EvaluateCoreSync(
        ClaimsPrincipal principal,
        Guid? bodyCustomerId);

    /// <summary>
    /// Future permission checks. Phase 8 has no permission catalog — returns true
    /// for authenticated principals so callers can adopt the hook early.
    /// </summary>
    bool IsPermissionAllowed(ClaimsPrincipal principal, string permissionCode);
}
