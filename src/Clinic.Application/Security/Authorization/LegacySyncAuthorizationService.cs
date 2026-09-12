using System.Security.Claims;
using Clinic.Application.Security;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mirrors current <c>MobileSyncAuthorizeAttribute</c> behavior until Phase 3.
/// Anonymous first pull (<c>last_pulled_at</c> null/≤0) remains allowed here only
/// so runtime stays compatible; Phase 3 removes that path.
/// </summary>
public sealed class LegacySyncAuthorizationService : ISyncAuthorizationService
{
    public SyncAuthorizationDecision EvaluateMobileSync(
        ClaimsPrincipal principal,
        Guid? bodyCustomerId,
        long? lastPulledAt)
    {
        bool isAuthenticated = principal.Identity?.IsAuthenticated == true;

        if (!isAuthenticated)
        {
            if (lastPulledAt is null or <= 0)
                return SyncAuthorizationDecision.Allow(MobileSyncAuthMode.BootstrapCatalog);

            return SyncAuthorizationDecision.Unauthorized();
        }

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

    public bool IsPairingBootstrapAllowed(string? apiKey, Guid customerId) =>
        !string.IsNullOrWhiteSpace(apiKey) && customerId != Guid.Empty;

    public bool IsCoreSyncAllowed(string? apiKey, Guid customerId) =>
        !string.IsNullOrWhiteSpace(apiKey) && customerId != Guid.Empty;
}
