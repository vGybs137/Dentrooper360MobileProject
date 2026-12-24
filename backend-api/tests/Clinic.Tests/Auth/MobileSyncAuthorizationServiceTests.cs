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
    public void EvaluateMobileSync_MatchingDeviceJwt_AllowsClinicSession()
    {
        Guid customerId = Guid.NewGuid();
        ClaimsPrincipal principal = CreateDevicePrincipal(customerId);

        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            principal,
            customerId,
            lastPulledAt: 0);

        Assert.Equal(SyncAuthorizationStatus.Allowed, decision.Status);
        Assert.Equal(MobileSyncAuthMode.FullClinical, decision.Mode);
        Assert.Null(decision.ProviderId);
        Assert.Null(decision.ClaimedSyncScope);
    }

    [Fact]
    public void EvaluateMobileSync_LegacyProviderJwt_IsUnauthorized()
    {
        Guid customerId = Guid.NewGuid();

        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            CreateLegacyProviderPrincipal(customerId),
            customerId,
            lastPulledAt: 0);

        Assert.Equal(SyncAuthorizationStatus.Unauthorized, decision.Status);
    }

    [Fact]
    public void EvaluateMobileSync_MismatchedCustomer_IsForbidden()
    {
        ClaimsPrincipal principal = CreateDevicePrincipal(Guid.NewGuid());

        SyncAuthorizationDecision decision = _service.EvaluateMobileSync(
            principal,
            Guid.NewGuid(),
            lastPulledAt: 1710000000000);

        Assert.Equal(SyncAuthorizationStatus.Forbidden, decision.Status);
    }

    [Fact]
    public void EvaluateMobileSync_MissingDeviceKind_IsUnauthorized()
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

        Assert.Equal(SyncAuthorizationStatus.Unauthorized, decision.Status);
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
    public void EvaluateCoreSync_DeviceOrLegacyProviderJwt_IsUnauthorized()
    {
        Guid customerId = Guid.NewGuid();

        Assert.Equal(
            SyncAuthorizationStatus.Unauthorized,
            _service.EvaluateCoreSync(CreateDevicePrincipal(customerId), customerId).Status);

        Assert.Equal(
            SyncAuthorizationStatus.Unauthorized,
            _service.EvaluateCoreSync(CreateLegacyProviderPrincipal(customerId), customerId).Status);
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
        ClaimsPrincipal principal = CreateDevicePrincipal(Guid.NewGuid());
        Assert.True(_service.IsPermissionAllowed(principal, "patients.read"));
        Assert.False(
            _service.IsPermissionAllowed(
                new ClaimsPrincipal(new ClaimsIdentity()),
                "patients.read"));
    }

    private static ClaimsPrincipal CreateLegacyProviderPrincipal(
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

    private static ClaimsPrincipal CreateDevicePrincipal(Guid customerId)
    {
        Guid deviceId = Guid.NewGuid();
        ClaimsIdentity identity = new(
            [
                new Claim("sub", deviceId.ToString("D")),
                new Claim(SecurityClaimTypes.SessionId, Guid.NewGuid().ToString("D")),
                new Claim(SecurityClaimTypes.RegistrationId, Guid.NewGuid().ToString("D")),
                new Claim(SecurityClaimTypes.CustomerId, customerId.ToString("D")),
                new Claim(SecurityClaimTypes.ProductId, "dentrooper360"),
                new Claim(SecurityClaimTypes.DeviceId, deviceId.ToString("D")),
                new Claim(SecurityClaimTypes.TokenKind, AuthTokenKinds.Device)
            ],
            authenticationType: "Bearer");

        return new ClaimsPrincipal(identity);
    }

    private static ClaimsPrincipal CreateCorePrincipal(Guid customerId, string productId = "dentrooper360")
    {
        ClaimsIdentity identity = new(
            [
                new Claim("sub", customerId.ToString("D")),
                new Claim(SecurityClaimTypes.SessionId, Guid.NewGuid().ToString("D")),
                new Claim(SecurityClaimTypes.CustomerId, customerId.ToString("D")),
                new Claim(SecurityClaimTypes.ProductId, productId),
                new Claim(SecurityClaimTypes.TokenKind, AuthTokenKinds.Core)
            ],
            authenticationType: "Bearer");

        return new ClaimsPrincipal(identity);
    }
}
