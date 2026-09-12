using System.Security.Claims;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Policy hook for mobile/core sync authorization.
/// Phase 3 replaces the anonymous first-pull bypass with bootstrap + JWT rules.
/// </summary>
public interface ISyncAuthorizationService
{
    /// <summary>
    /// Legacy-compatible decision used until Phase 3 ships dedicated bootstrap endpoint.
    /// </summary>
    SyncAuthorizationDecision EvaluateMobileSync(
        ClaimsPrincipal principal,
        Guid? bodyCustomerId,
        long? lastPulledAt);

    bool IsPairingBootstrapAllowed(string? apiKey, Guid customerId);

    bool IsCoreSyncAllowed(string? apiKey, Guid customerId);
}
