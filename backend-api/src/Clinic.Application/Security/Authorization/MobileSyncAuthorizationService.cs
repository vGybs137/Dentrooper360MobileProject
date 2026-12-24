using System.Security.Claims;
using Clinic.Contracts.Auth;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mobile Watermelon pull/push require an authenticated device access JWT whose <c>customer_id</c>
/// matches the request body. Core sync requires an authenticated core access JWT whose
/// <c>customer_id</c> matches the request body.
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

        string? sessionIdText = principal.FindFirst(SecurityClaimTypes.SessionId)?.Value;
        string? regIdText = principal.FindFirst(SecurityClaimTypes.RegistrationId)?.Value;
        string? deviceIdText = principal.FindFirst(SecurityClaimTypes.DeviceId)?.Value;
        string? productId = principal.FindFirst(SecurityClaimTypes.ProductId)?.Value;
        string? claimCustomerId = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;

        if (!Guid.TryParse(sessionIdText, out Guid sessionId) || sessionId == Guid.Empty ||
            !Guid.TryParse(regIdText, out Guid regId) || regId == Guid.Empty ||
            !Guid.TryParse(deviceIdText, out Guid deviceId) || deviceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(productId) ||
            string.IsNullOrWhiteSpace(claimCustomerId) ||
            !Guid.TryParse(claimCustomerId, out Guid claimId) ||
            claimId == Guid.Empty)
        {
            return SyncAuthorizationDecision.Unauthorized();
        }

        if (bodyCustomerId is null || claimId != bodyCustomerId.Value)
            return SyncAuthorizationDecision.Forbidden();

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

        string? sessionIdText = principal.FindFirst(SecurityClaimTypes.SessionId)?.Value;
        string? claimCustomerId = principal.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        string? productId = principal.FindFirst(SecurityClaimTypes.ProductId)?.Value;

        if (!Guid.TryParse(sessionIdText, out Guid sessionId) || sessionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(claimCustomerId) ||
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
