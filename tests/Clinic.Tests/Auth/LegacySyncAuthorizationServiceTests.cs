using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Authorization;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class LegacySyncAuthorizationServiceTests
{
    private readonly LegacySyncAuthorizationService _service = new();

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
    public void EvaluateMobileSync_MatchingJwt_AllowsFullClinical()
    {
        Guid customerId = Guid.NewGuid();
        ClaimsPrincipal principal = CreatePrincipal(customerId);

        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            principal,
            customerId,
            lastPulledAt: 0);

        Assert.Equal(SyncAuthorizationStatus.Allowed, decision.Status);
        Assert.Equal(MobileSyncAuthMode.FullClinical, decision.Mode);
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
    public void IsPairingBootstrapAllowed_IsAlwaysFalse()
    {
        Assert.False(_service.IsPairingBootstrapAllowed("any-key", Guid.NewGuid()));
    }

    private static ClaimsPrincipal CreatePrincipal(Guid customerId)
    {
        ClaimsIdentity identity = new(
            [
                new Claim(SecurityClaimTypes.CustomerId, customerId.ToString())
            ],
            authenticationType: "Bearer");

        return new ClaimsPrincipal(identity);
    }
}
