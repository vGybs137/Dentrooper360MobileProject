using System.Security.Claims;
using Clinic.Application.Security;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mobile Watermelon pull/push require a JWT whose <c>customer_id</c> matches the body.
/// There is no anonymous first-pull bypass and no pairing bootstrap catalog mode.
/// </summary>
public sealed class LegacySyncAuthorizationService : ISyncAuthorizationService
{
    public SyncAuthorizationDecision EvaluateMobileSync(
        ClaimsPrincipal principal,
        Guid? bodyCustomerId,
        long? lastPulledAt)
    {
        _ = lastPulledAt;

        if (principal.Identity?.IsAuthenticated != true)
            return SyncAuthorizationDecision.Unauthorized();

        string? claimCustomerId = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        if (bodyCustomerId is null ||
            string.IsNullOrWhiteSpace(claimCustomerId) ||
            !Guid.TryParse(claimCustomerId, out Guid claimId) ||
            claimId != bodyCustomerId.Value)
        {
            return SyncAuthorizationDecision.Forbidden();
        }

        return SyncAuthorizationDecision.Allow(MobileSyncAuthMode.FullClinical);
    }

    public bool IsPairingBootstrapAllowed(string? apiKey, Guid customerId) => false;

    public bool IsCoreSyncAllowed(string? apiKey, Guid customerId) =>
        !string.IsNullOrWhiteSpace(apiKey) && customerId != Guid.Empty;
}
