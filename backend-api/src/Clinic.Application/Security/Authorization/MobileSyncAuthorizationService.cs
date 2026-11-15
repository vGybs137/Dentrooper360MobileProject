using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;

namespace Clinic.Application.Security.Authorization;

/// <summary>
/// Mobile Watermelon pull/push require a JWT whose <c>customer_id</c> matches the body
/// and that carries <c>sync_scope</c> (RBAC-ready). Server DB membership remains the
/// source of truth for which rows are included in sync.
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

        string? providerId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        string? role = principal.FindFirst(SecurityClaimTypes.Role)?.Value
            ?? principal.FindFirst(ClaimTypes.Role)?.Value;
        string? syncScopeClaim = principal.FindFirst(SecurityClaimTypes.SyncScope)?.Value;
        if (string.IsNullOrWhiteSpace(syncScopeClaim))
            return SyncAuthorizationDecision.Forbidden();

        if (syncScopeClaim is not MobileSyncScopeCodes.FullClinic and not MobileSyncScopeCodes.ProviderPanel)
            return SyncAuthorizationDecision.Forbidden();

        int? scopeVersion = int.TryParse(
            principal.FindFirst(SecurityClaimTypes.ScopeVersion)?.Value,
            out int version)
            ? version
            : null;

        return SyncAuthorizationDecision.Allow(
            MobileSyncAuthMode.FullClinical,
            providerId,
            role,
            syncScopeClaim,
            scopeVersion);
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
