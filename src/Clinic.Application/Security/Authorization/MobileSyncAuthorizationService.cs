using System.Security.Claims;
using Clinic.Application.Security;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mobile Watermelon pull/push require a JWT whose <c>customer_id</c> matches the body.
/// Every mobile sync (including first post-login) requires authentication.
/// </summary>
public sealed class MobileSyncAuthorizationService : ISyncAuthorizationService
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

    public bool IsCoreSyncAllowed(string? apiKey, Guid customerId) =>
        !string.IsNullOrWhiteSpace(apiKey) && customerId != Guid.Empty;
}
