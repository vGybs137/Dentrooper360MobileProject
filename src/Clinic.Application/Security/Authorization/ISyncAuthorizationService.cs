using System.Security.Claims;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Policy hook for mobile/core sync authorization.
/// Mobile sync always requires JWT + matching <c>customer_id</c> (including first post-login sync).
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
    /// Reserved; pairing bootstrap catalog sync is not used. Always false.
    /// </summary>
    bool IsPairingBootstrapAllowed(string? apiKey, Guid customerId);

    bool IsCoreSyncAllowed(string? apiKey, Guid customerId);
}
