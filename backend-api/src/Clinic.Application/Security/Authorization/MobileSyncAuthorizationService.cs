using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mobile Watermelon pull/push require a device JWT whose <c>customer_id</c> matches the body.
/// Core sync stays on the core token. The device session is the clinic, not a provider.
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

        if (!string.Equals(
                principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value,
                AuthTokenKinds.Device,
                StringComparison.Ordinal))
        {
            return SyncAuthorizationDecision.Unauthorized();
        }

        string? claimCustomerId = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        if (bodyCustomerId is null ||
            string.IsNullOrWhiteSpace(claimCustomerId) ||
            !Guid.TryParse(claimCustomerId, out Guid claimId) ||
            claimId == Guid.Empty ||
            claimId != bodyCustomerId.Value)
        {
            return SyncAuthorizationDecision.Forbidden();
        }

        return SyncAuthorizationDecision.Allow(MobileSyncAuthMode.FullClinical);
    }

    public SyncAuthorizationDecision EvaluateCoreSync(
        ClaimsPrincipal principal,
        Guid? bodyCustomerId)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return SyncAuthorizationDecision.Unauthorized();

        string? tokenKind = principal.FindFirst(SecurityClaimTypes.TokenKind)?.Value;
        if (tokenKind is not AuthTokenKinds.Core)
            return SyncAuthorizationDecision.Unauthorized();

        string? claimCustomerId = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        string? productId = principal.FindFirst(SecurityClaimTypes.ProductId)?.Value;
        if (string.IsNullOrWhiteSpace(claimCustomerId) ||
            string.IsNullOrWhiteSpace(productId) ||
            !Guid.TryParse(claimCustomerId, out Guid claimId) ||
            claimId == Guid.Empty)
        {
            return SyncAuthorizationDecision.Unauthorized();
        }

        if (bodyCustomerId is null || claimId != bodyCustomerId.Value)
            return SyncAuthorizationDecision.Forbidden();

        return SyncAuthorizationDecision.Allow(MobileSyncAuthMode.Core);
    }

    public bool IsPermissionAllowed(ClaimsPrincipal principal, string permissionCode)
    {
        _ = permissionCode;
        return principal.Identity?.IsAuthenticated == true;
    }
}
