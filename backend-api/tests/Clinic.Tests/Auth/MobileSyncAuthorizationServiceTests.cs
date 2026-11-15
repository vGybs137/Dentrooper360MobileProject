using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Authorization;
using Clinic.Contracts.Auth;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class MobileSyncAuthorizationServiceTests
{
    private readonly MobileSyncAuthorizationService _service = new();

    [Fact]
    public void EvaluateMobileSync_UnauthenticatedFirstPull_IsUnauthorized()
    {
        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            new ClaimsPrincipal(new ClaimsIdentity()),
            Guid.NewGuid(),
            lastPulledAt: 0);

        Assert.Equal(SyncAuthorizationStatus.Unauthorized, decision.Status);
    }

    [Fact]
    public void EvaluateMobileSync_MatchingJwt_AllowsFullClinicalAndExposesClaims()
    {
        Guid customerId = Guid.NewGuid();
        ClaimsPrincipal principal = CreatePrincipal(
            customerId,
            role: "PROVIDER",
            syncScope: MobileSyncScopeCodes.ProviderPanel,
            scopeVersion: 2,
            providerId: "provider-1");

        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            principal,
            customerId,
            lastPulledAt: 0);

        Assert.Equal(SyncAuthorizationStatus.Allowed, decision.Status);
        Assert.Equal(MobileSyncAuthMode.FullClinical, decision.Mode);
        Assert.Equal("provider-1", decision.ProviderId);
        Assert.Equal("PROVIDER", decision.ClaimedRole);
        Assert.Equal(MobileSyncScopeCodes.ProviderPanel, decision.ClaimedSyncScope);
        Assert.Equal(2, decision.ClaimedScopeVersion);
    }

    [Fact]
    public void EvaluateMobileSync_MismatchedCustomer_IsForbidden()
    {
        ClaimsPrincipal principal = CreatePrincipal(Guid.NewGuid());

        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            principal,
            Guid.NewGuid(),
            lastPulledAt: 1710000000000);

        Assert.Equal(SyncAuthorizationStatus.Forbidden, decision.Status);
    }

    [Fact]
    public void EvaluateMobileSync_MissingSyncScopeClaim_IsForbidden()
    {
        Guid customerId = Guid.NewGuid();
        ClaimsIdentity identity = new(
            [
                new Claim(SecurityClaimTypes.CustomerId, customerId.ToString())
            ],
            authenticationType: "Bearer");

        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            new ClaimsPrincipal(identity),
            customerId,
            lastPulledAt: 0);

        Assert.Equal(SyncAuthorizationStatus.Forbidden, decision.Status);
    }

    [Fact]
    public void EvaluateCoreSync_MatchingCoreJwt_Allows()
    {
        Guid customerId = Guid.NewGuid();
        ClaimsPrincipal principal = CreateCorePrincipal(customerId);

        SyncAuthorizationDecision decision = _service.EvaluateCoreSync(principal, customerId);

        Assert.Equal(SyncAuthorizationStatus.Allowed, decision.Status);
        Assert.Equal(MobileSyncAuthMode.Core, decision.Mode);
    }

    [Fact]
    public void EvaluateCoreSync_MobileJwt_IsUnauthorized()
    {
        Guid customerId = Guid.NewGuid();
        ClaimsPrincipal principal = CreatePrincipal(customerId);

        SyncAuthorizationDecision decision = _service.EvaluateCoreSync(principal, customerId);

        Assert.Equal(SyncAuthorizationStatus.Unauthorized, decision.Status);
    }

    [Fact]
    public void EvaluateCoreSync_MismatchedCustomer_IsForbidden()
    {
        ClaimsPrincipal principal = CreateCorePrincipal(Guid.NewGuid());

        SyncAuthorizationDecision decision = _service.EvaluateCoreSync(principal, Guid.NewGuid());

        Assert.Equal(SyncAuthorizationStatus.Forbidden, decision.Status);
    }

    [Fact]
    public void IsPermissionAllowed_PassesForAuthenticatedPrincipal()
    {
        ClaimsPrincipal principal = CreatePrincipal(Guid.NewGuid());
        Assert.True(_service.IsPermissionAllowed(principal, "patients.read"));
        Assert.False(
            _service.IsPermissionAllowed(
                new ClaimsPrincipal(new ClaimsIdentity()),
                "patients.read"));
    }

    private static ClaimsPrincipal CreatePrincipal(
        Guid customerId,
        string role = "RECEPTION",
        string syncScope = MobileSyncScopeCodes.FullClinic,
        int scopeVersion = 1,
        string providerId = "provider-1")
    {
        ClaimsIdentity identity = new(
            [
                new Claim("sub", providerId),
                new Claim(SecurityClaimTypes.CustomerId, customerId.ToString()),
                new Claim(SecurityClaimTypes.Role, role),
                new Claim(SecurityClaimTypes.SyncScope, syncScope),
                new Claim(SecurityClaimTypes.ScopeVersion, scopeVersion.ToString())
            ],
            authenticationType: "Bearer");

        return new ClaimsPrincipal(identity);
    }

    private static ClaimsPrincipal CreateCorePrincipal(Guid customerId, string productId = "dentrooper360")
    {
        ClaimsIdentity identity = new(
            [
                new Claim("sub", customerId.ToString()),
                new Claim(SecurityClaimTypes.CustomerId, customerId.ToString()),
                new Claim(SecurityClaimTypes.ProductId, productId),
                new Claim(SecurityClaimTypes.TokenKind, AuthTokenKinds.Core)
            ],
            authenticationType: "Bearer");

        return new ClaimsPrincipal(identity);
    }
}
