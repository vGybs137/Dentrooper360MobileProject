using System.Security.Claims;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Policy hook for mobile/core sync authorization.
/// Mobile sync always requires JWT + matching <c>customer_id</c>.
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
}
