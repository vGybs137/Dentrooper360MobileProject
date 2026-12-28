using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Clinic.Application.Security;
using Clinic.Application.Security.Options;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class Phase1RelationalAuthIntegrationTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public Phase1RelationalAuthIntegrationTests()
    {
        _factory = new SqliteAuthWebApplicationFactory();
        _client = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task TokenIsolation_RejectsCrossTypeWrongKeyWrongAudienceWrongAlgAndLegacyProviderJwts()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        CoreSessionTokens core = await AuthTestSeed.IssueCoreSessionAsync(
            _factory.Services,
            user.CustomerId,
            installationId: "install-1");
        var (device, provider) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        // GET /api/sync accepts valid Core and Device tokens.
        var (coreProbe, _) = await CorePushHttp.GetJsonAsync(_client, "/api/sync", bearerToken: core.AccessToken);
        var (deviceProbe, _) = await CorePushHttp.GetJsonAsync(_client, "/api/sync", bearerToken: device.AccessToken);
        Assert.Equal(HttpStatusCode.OK, coreProbe.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deviceProbe.StatusCode);

        // Cross-endpoint rejection: Core token on Device/Provider endpoints -> 401.
        var (coreOnMobilePull, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""{ "customer_id": "{{user.CustomerId}}", "last_pulled_at": 0 }""",
            bearerToken: core.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, coreOnMobilePull.StatusCode);

        var (coreOnMe, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: core.AccessToken,
            providerSessionToken: provider.RawToken);
        Assert.Equal(HttpStatusCode.Unauthorized, coreOnMe.StatusCode);

        // Device token on Core endpoint -> 401.
        var (deviceOnCorePush, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(user.CustomerId, Guid.NewGuid(), """{ "titles": { "created": [] } }"""),
            attachCoreAuth: false,
            bearerToken: device.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, deviceOnCorePush.StatusCode);

        // Core JWT signed with DeviceSigningKey (no key fallback!) -> 401.
        string coreSignedWithDeviceKey = TestJwt.CreateUnpersistedCore(
            user.CustomerId,
            sessionId: core.SessionId,
            installationId: "install-1",
            signingKey: TestJwt.DeviceSigningKey);
        var (wrongKeyCore, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(user.CustomerId, Guid.NewGuid(), """{ "titles": { "created": [] } }"""),
            attachCoreAuth: false,
            bearerToken: coreSignedWithDeviceKey);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongKeyCore.StatusCode);

        // Device JWT signed with CoreSigningKey -> 401.
        string deviceSignedWithCoreKey = TestJwt.CreateUnpersistedDevice(
            user.CustomerId,
            Guid.Parse(device.DeviceId),
            sessionId: device.SessionId,
            registrationId: device.RegistrationId,
            signingKey: TestJwt.CoreSigningKey);
        var (wrongKeyDevice, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: deviceSignedWithCoreKey);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongKeyDevice.StatusCode);

        // Wrong audience -> 401.
        string wrongAudienceCore = TestJwt.CreateUnpersistedCore(
            user.CustomerId,
            sessionId: core.SessionId,
            installationId: "install-1",
            audience: TestJwt.DeviceAudience);
        var (badAudResp, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(user.CustomerId, Guid.NewGuid(), """{ "titles": { "created": [] } }"""),
            attachCoreAuth: false,
            bearerToken: wrongAudienceCore);
        Assert.Equal(HttpStatusCode.Unauthorized, badAudResp.StatusCode);

        // Wrong algorithm (HS384 instead of HS256) -> 401.
        string hs384Token = CreateHs384CoreToken(user.CustomerId, core.SessionId, "install-1");
        var (hs384Resp, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(user.CustomerId, Guid.NewGuid(), """{ "titles": { "created": [] } }"""),
            attachCoreAuth: false,
            bearerToken: hs384Token);
        Assert.Equal(HttpStatusCode.Unauthorized, hs384Resp.StatusCode);

        // Legacy provider JWT rejected everywhere -> 401.
        string legacyProviderJwt = TestJwt.CreateLegacyProviderJwt(user.CustomerId.ToString("D"), user.ProviderId);
        var (legacyMe, _) = await CorePushHttp.GetJsonAsync(_client, "/api/auth/me", bearerToken: legacyProviderJwt);
        var (legacySync, _) = await CorePushHttp.GetJsonAsync(_client, "/api/sync", bearerToken: legacyProviderJwt);
        Assert.Equal(HttpStatusCode.Unauthorized, legacyMe.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, legacySync.StatusCode);
    }

    [Fact]
    public async Task Lifetimes_Enforce60mCoreJwt90dCoreRefresh10mDeviceJwt30dDeviceRefresh7dSlidingAnd30dAbsoluteProviderSession()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        CoreSessionTokens core = await AuthTestSeed.IssueCoreSessionAsync(_factory.Services, user.CustomerId);
        var (device, provider) = await AuthTestSeed.IssueAuthenticatedProviderAsync(_factory.Services, user.CustomerId);

        // At +9m59s: Device JWT (10m) is still valid; Core JWT (60m) is valid.
        _factory.Clock.Advance(TimeSpan.FromMinutes(9).Add(TimeSpan.FromSeconds(59)));
        var (deviceBeforeExpiry, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: device.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deviceBeforeExpiry.StatusCode);

        // At +10m01s: Device JWT is expired (401), Core JWT (60m) is still valid (200).
        _factory.Clock.Advance(TimeSpan.FromSeconds(2));
        var (deviceAfterExpiry, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: device.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, deviceAfterExpiry.StatusCode);

        var (coreAt10m, _) = await CorePushHttp.GetJsonAsync(_client, "/api/sync", bearerToken: core.AccessToken);
        Assert.Equal(HttpStatusCode.OK, coreAt10m.StatusCode);

        // At +60m01s: Core JWT expires (401), but Core refresh (90d) still rotates!
        _factory.Clock.Advance(TimeSpan.FromMinutes(50));
        var (coreAfter60m, _) = await CorePushHttp.GetJsonAsync(_client, "/api/sync", bearerToken: core.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, coreAfter60m.StatusCode);

        // Advance to +6 days from T0: refresh device token (slides DeviceSession to +36d),
        // and use ProviderSession on /api/auth/me (slides ProviderSession to +13d, capped by +30d).
        _factory.Clock.Advance(TimeSpan.FromDays(6) - TimeSpan.FromMinutes(60) - TimeSpan.FromSeconds(1));
        var (deviceRefreshAt6d, deviceRefreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{device.RefreshToken}}" }""");
        Assert.Equal(HttpStatusCode.OK, deviceRefreshAt6d.StatusCode);
        string currentDeviceAccess = CorePushHttp.Data(deviceRefreshBody).GetProperty("access_token").GetString()!;
        string currentDeviceRefresh = CorePushHttp.Data(deviceRefreshBody).GetProperty("refresh_token").GetString()!;

        var (meAt6d, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: currentDeviceAccess,
            providerSessionToken: provider.RawToken);
        Assert.Equal(HttpStatusCode.OK, meAt6d.StatusCode);

        // Keep touching ProviderSession every 6 days (day 12, 18, 24, 29) up to the 30-day absolute cap.
        foreach (int stepDays in new[] { 6, 6, 6, 5 })
        {
            _factory.Clock.Advance(TimeSpan.FromDays(stepDays));
            var (refResp, refBody) = await CorePushHttp.PostJsonAsync(
                _client,
                "/api/auth/refresh",
                $$"""{ "refresh_token": "{{currentDeviceRefresh}}" }""");
            Assert.Equal(HttpStatusCode.OK, refResp.StatusCode);
            currentDeviceAccess = CorePushHttp.Data(refBody).GetProperty("access_token").GetString()!;
            currentDeviceRefresh = CorePushHttp.Data(refBody).GetProperty("refresh_token").GetString()!;

            var (meStep, _) = await CorePushHttp.GetJsonAsync(
                _client,
                "/api/auth/me",
                bearerToken: currentDeviceAccess,
                providerSessionToken: provider.RawToken);
            Assert.Equal(HttpStatusCode.OK, meStep.StatusCode);
        }

        // Now at T0 + 29d. Advance 1 day + 1 second -> T0 + 30d + 1s (past 30-day absolute max!).
        // Even though ProviderSession had activity 1 day ago, the 30-day absolute ceiling rejects it!
        _factory.Clock.Advance(TimeSpan.FromDays(1).Add(TimeSpan.FromSeconds(1)));
        var (refAt30d, refAt30dBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{currentDeviceRefresh}}" }""");
        Assert.Equal(HttpStatusCode.OK, refAt30d.StatusCode);
        currentDeviceAccess = CorePushHttp.Data(refAt30dBody).GetProperty("access_token").GetString()!;
        currentDeviceRefresh = CorePushHttp.Data(refAt30dBody).GetProperty("refresh_token").GetString()!;

        var (mePastAbsoluteMax, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: currentDeviceAccess,
            providerSessionToken: provider.RawToken);
        Assert.Equal(HttpStatusCode.Unauthorized, mePastAbsoluteMax.StatusCode);

        // Advance another 30 days + 1 second without device activity -> Device refresh (30d inactivity) expires!
        _factory.Clock.Advance(TimeSpan.FromDays(30).Add(TimeSpan.FromSeconds(1)));
        var (expiredDeviceRefresh, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{currentDeviceRefresh}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, expiredDeviceRefresh.StatusCode);

        // Meanwhile at T0 + 60d, Core refresh (90d inactivity from T0) is STILL valid and slides to T0 + 150d!
        var (coreRefreshAt60d, coreRefreshAt60dBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{core.RefreshToken}}" }""");
        Assert.Equal(HttpStatusCode.OK, coreRefreshAt60d.StatusCode);
        string rotatedCoreRefresh = CorePushHttp.Data(coreRefreshAt60dBody).GetProperty("refresh_token").GetString()!;

        // Advance 90 days + 1 second without Core activity -> Core refresh expires!
        _factory.Clock.Advance(TimeSpan.FromDays(90).Add(TimeSpan.FromSeconds(1)));
        var (expiredCoreRefresh, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedCoreRefresh}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, expiredCoreRefresh.StatusCode);
    }

    [Fact]
    public async Task ProviderSessionIndependence_MultipleSessionsPerDeviceAndDeviceRefreshNeverRenewsProviderSession()
    {
        AuthTestUser providerA = AuthTestSeed.SeedProvider(_factory.Services, username: "doc_a");
        AuthTestUser providerB = AuthTestSeed.SeedProvider(
            _factory.Services,
            customerId: providerA.CustomerId,
            username: "doc_b");

        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory.Services, providerA.CustomerId);
        DeviceSessionTokens deviceSession = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            providerA.CustomerId,
            pairing.DeviceId);

        // Log in BOTH Provider A and Provider B on the SAME device registration!
        var (loginAResp, loginABody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "customer_id": "{{providerA.CustomerId}}",
              "username": "doc_a",
              "password": "{{AuthTestSeed.Password}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: deviceSession.AccessToken);
        Assert.Equal(HttpStatusCode.OK, loginAResp.StatusCode);
        string tokenA = CorePushHttp.Data(loginABody).GetProperty("provider_session_token").GetString()!;
        DateTimeOffset initialExpiresA = CorePushHttp.Data(loginABody)
            .GetProperty("provider_session_expires_at")
            .GetDateTimeOffset();

        var (loginBResp, loginBBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "customer_id": "{{providerA.CustomerId}}",
              "username": "doc_b",
              "password": "{{AuthTestSeed.Password}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: deviceSession.AccessToken);
        Assert.Equal(HttpStatusCode.OK, loginBResp.StatusCode);
        string tokenB = CorePushHttp.Data(loginBBody).GetProperty("provider_session_token").GetString()!;

        // Both provider sessions work independently on the same device!
        var (meA, meABody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceSession.AccessToken,
            providerSessionToken: tokenA);
        var (meB, meBBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceSession.AccessToken,
            providerSessionToken: tokenB);
        Assert.Equal(HttpStatusCode.OK, meA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, meB.StatusCode);
        Assert.Equal(providerA.ProviderId, CorePushHttp.Data(meABody).GetProperty("id").GetString());
        Assert.Equal(providerB.ProviderId, CorePushHttp.Data(meBBody).GetProperty("id").GetString());

        // Advance 5 days and refresh the DEVICE session ONLY (do NOT touch tokenA).
        _factory.Clock.Advance(TimeSpan.FromDays(5));
        var (refreshResp, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{deviceSession.RefreshToken}}" }""");
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
        string refreshedDeviceAccess = CorePushHttp.Data(refreshBody).GetProperty("access_token").GetString()!;
        string refreshedDeviceRefresh = CorePushHttp.Data(refreshBody).GetProperty("refresh_token").GetString()!;

        // Verify in SQLite that Device refresh NEVER modified ProviderSession A's ExpiresAt!
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            string hashA = RefreshTokenGenerator.HashToken(tokenA);
            ProviderSession storedA = await db.ProviderSessions.AsNoTracking()
                .SingleAsync(s => s.CredentialHash == hashA);
            Assert.Equal(initialExpiresA, storedA.ExpiresAt);
        }

        // Touch ONLY Provider B at day 5 (sliding B to day 12), leaving A untouched at day 7.
        var (meBAt5d, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: refreshedDeviceAccess,
            providerSessionToken: tokenB);
        Assert.Equal(HttpStatusCode.OK, meBAt5d.StatusCode);

        // Advance 2 days + 1 second (to T0 + 7d + 1s):
        // Refresh device JWT so we have a fresh 10m device access token.
        _factory.Clock.Advance(TimeSpan.FromDays(2).Add(TimeSpan.FromSeconds(1)));
        var (refreshResp2, refreshBody2) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshedDeviceRefresh}}" }""");
        Assert.Equal(HttpStatusCode.OK, refreshResp2.StatusCode);
        string deviceAccessAt7d = CorePushHttp.Data(refreshBody2).GetProperty("access_token").GetString()!;

        // Provider A expired at T0 + 7d because device refresh did NOT renew it!
        var (meAAfter7d, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceAccessAt7d,
            providerSessionToken: tokenA);
        Assert.Equal(HttpStatusCode.Unauthorized, meAAfter7d.StatusCode);

        // Provider B is STILL active because B was used at day 5!
        var (meBAfter7d, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceAccessAt7d,
            providerSessionToken: tokenB);
        Assert.Equal(HttpStatusCode.OK, meBAfter7d.StatusCode);
    }

    [Fact]
    public async Task SessionBindings_RejectCrossDeviceCrossRegistrationCrossTenantAndInstallationMismatches()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(_factory.Services);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(_factory.Services);

        var (device1ClinicA, providerOnDevice1) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            clinicA.CustomerId);
        DeviceSessionTokens device2ClinicA = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            clinicA.CustomerId);
        DeviceSessionTokens deviceClinicB = await AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            clinicB.CustomerId);

        // Presenting ProviderSession bound to Device 1 alongside Device 2's JWT (same tenant!) -> 401!
        var (wrongDeviceResp, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: device2ClinicA.AccessToken,
            providerSessionToken: providerOnDevice1.RawToken);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongDeviceResp.StatusCode);

        // Presenting ProviderSession bound to Clinic A alongside Clinic B's Device JWT -> 401!
        var (wrongTenantResp, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceClinicB.AccessToken,
            providerSessionToken: providerOnDevice1.RawToken);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongTenantResp.StatusCode);

        // CoreSession installation binding: JWT claiming different installation_id than persisted CoreSession -> 401!
        CoreSessionTokens coreBound = await AuthTestSeed.IssueCoreSessionAsync(
            _factory.Services,
            clinicA.CustomerId,
            installationId: "install-alpha");
        string mismatchedInstallationJwt = TestJwt.CreateUnpersistedCore(
            clinicA.CustomerId,
            sessionId: coreBound.SessionId,
            installationId: "install-beta");
        var (badInstallResp, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/sync",
            bearerToken: mismatchedInstallationJwt);
        Assert.Equal(HttpStatusCode.Unauthorized, badInstallResp.StatusCode);

        // Original matching installation_id succeeds -> 200.
        var (okInstallResp, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/sync",
            bearerToken: coreBound.AccessToken);
        Assert.Equal(HttpStatusCode.OK, okInstallResp.StatusCode);
        _ = device1ClinicA;
    }

    [Fact]
    public async Task ConcurrentRefresh_SingleConsumptionAndReuseDetectionLeaveZeroActiveCredentials()
    {
        Guid customerId = Guid.NewGuid();
        DeviceSessionTokens session = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, customerId);

        // Launch 8 parallel refresh requests presenting the SAME initial refresh token against SQLite.
        Task<(HttpResponseMessage Response, JsonDocument Body)>[] tasks = Enumerable.Range(0, 8)
            .Select(_ => CorePushHttp.PostJsonAsync(
                _client,
                "/api/auth/refresh",
                $$"""{ "refresh_token": "{{session.RefreshToken}}" }"""))
            .ToArray();

        (HttpResponseMessage Response, JsonDocument Body)[] responses = await Task.WhenAll(tasks);

        int okCount = responses.Count(r => r.Response.StatusCode == HttpStatusCode.OK);
        int unauthorizedCount = responses.Count(r => r.Response.StatusCode == HttpStatusCode.Unauthorized);

        // At most ONE request could consume the initial token; the remaining 7 concurrent replays
        // trigger reuse detection and revoke the entire session family!
        Assert.Equal(1, okCount);
        Assert.Equal(7, unauthorizedCount);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        DeviceSession persistedSession = await db.DeviceSessions.AsNoTracking()
            .SingleAsync(s => s.Id == session.SessionId);
        Assert.NotNull(persistedSession.RevokedAt);

        int activeRefreshTokens = await db.SessionRefreshTokens.AsNoTracking()
            .CountAsync(t => t.SessionId == session.SessionId && t.RevokedAt == null);
        Assert.Equal(0, activeRefreshTokens);

        int consumedCount = await db.SessionRefreshTokens.AsNoTracking()
            .CountAsync(t => t.SessionId == session.SessionId && t.ConsumedAt != null);
        Assert.Equal(1, consumedCount);
    }

    [Fact]
    public async Task ConcurrentRotationAndRevocation_NeverLeavesUnauthorizedActiveCredentials()
    {
        for (int iteration = 0; iteration < 15; iteration++)
        {
            Guid customerId = Guid.NewGuid();
            CoreSessionTokens coreSession = await AuthTestSeed.IssueCoreSessionAsync(
                _factory.Services,
                customerId,
                installationId: $"node-{iteration}");

            Task<(HttpResponseMessage Response, JsonDocument Body)> rotateTask = Task.Run(() =>
                CorePushHttp.PostJsonAsync(
                    _client,
                    "/api/auth/refresh",
                    $$"""{ "refresh_token": "{{coreSession.RefreshToken}}" }"""));

            Task<(HttpResponseMessage Response, JsonDocument Body)> revokeTask = Task.Run(() =>
                CorePushHttp.PostJsonAsync(
                    _client,
                    "/api/auth/logout",
                    $$"""{ "refresh_token": "{{coreSession.RefreshToken}}" }"""));

            await Task.WhenAll(rotateTask, revokeTask);

            using IServiceScope scope = _factory.Services.CreateScope();
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

            CoreSession persisted = await db.CoreSessions.AsNoTracking()
                .SingleAsync(s => s.Id == coreSession.SessionId);
            Assert.NotNull(persisted.RevokedAt);

            int activeTokens = await db.SessionRefreshTokens.AsNoTracking()
                .CountAsync(t => t.SessionId == coreSession.SessionId && t.RevokedAt == null);
            Assert.Equal(0, activeTokens);
        }
    }

    [Fact]
    public async Task RegistrationRecoveryCredentialFoundation_EnforcesHashOnlyStorage365dLifetimeSingleUseAndReuseRevocation()
    {
        Guid customerId = Guid.NewGuid();
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory.Services, customerId);

        IssuedRegistrationRecoveryCredential issued;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            IRegistrationRecoveryCredentialService service =
                scope.ServiceProvider.GetRequiredService<IRegistrationRecoveryCredentialService>();
            issued = await service.IssueForRegistrationAsync(
                pairing.RegistrationId,
                customerId,
                "dentrooper360",
                pairing.DeviceId,
                CancellationToken.None);
        }

        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(issued.RawToken));
        Assert.Equal(_factory.Clock.GetUtcNow().AddDays(365), issued.ExpiresAt);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            RegistrationRecoveryCredential stored = await db.RegistrationRecoveryCredentials.AsNoTracking()
                .SingleAsync(c => c.Id == issued.CredentialId);
            Assert.NotEqual(issued.RawToken, stored.CredentialHash);
            Assert.Equal(RefreshTokenGenerator.HashToken(issued.RawToken), stored.CredentialHash);
        }

        // Advance 200 days (< 365d) and rotate recovery credential -> slides to +365d from new timestamp.
        _factory.Clock.Advance(TimeSpan.FromDays(200));
        RegistrationRecoveryRotationResult rotated;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            IRegistrationRecoveryCredentialService service =
                scope.ServiceProvider.GetRequiredService<IRegistrationRecoveryCredentialService>();
            rotated = await service.RotateAsync(issued.RawToken, CancellationToken.None);
        }

        Assert.Equal(RegistrationRecoveryRotationStatus.Rotated, rotated.Status);
        Assert.NotNull(rotated.Credential);
        Assert.Equal(_factory.Clock.GetUtcNow().AddDays(365), rotated.Credential!.ExpiresAt);

        // Replaying the consumed recovery credential triggers ReuseDetected and revokes the family!
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            IRegistrationRecoveryCredentialService service =
                scope.ServiceProvider.GetRequiredService<IRegistrationRecoveryCredentialService>();
            RegistrationRecoveryRotationResult replay = await service.RotateAsync(issued.RawToken, CancellationToken.None);
            Assert.Equal(RegistrationRecoveryRotationStatus.ReuseDetected, replay.Status);

            RegistrationRecoveryRotationResult successor = await service.RotateAsync(
                rotated.Credential.RawToken,
                CancellationToken.None);
            Assert.Equal(RegistrationRecoveryRotationStatus.Revoked, successor.Status);
        }
    }

    [Fact]
    public async Task RelationalDatabaseConstraints_EnforceSingleActiveRefreshPerSessionAndCheckConstraints()
    {
        Guid customerId = Guid.NewGuid();
        CoreSessionTokens core = await AuthTestSeed.IssueCoreSessionAsync(_factory.Services, customerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        // Filtered unique index UX_session_refresh_tokens_active_session rejects a second unrevoked token!
        db.SessionRefreshTokens.Add(new SessionRefreshToken
        {
            Id = Guid.NewGuid(),
            TokenKind = AuthTokenKinds.CoreRefresh,
            SessionId = core.SessionId,
            CoreSessionId = core.SessionId,
            CustomerId = customerId,
            ProductId = "dentrooper360",
            TokenHash = RefreshTokenGenerator.HashToken(RefreshTokenGenerator.GenerateOpaqueToken()),
            CreatedAt = _factory.Clock.GetUtcNow(),
            ExpiresAt = _factory.Clock.GetUtcNow().AddDays(90)
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // Check constraint CK_session_refresh_tokens_kind_binding rejects core_refresh with device_id set!
        CoreSession secondSession = new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            ProductId = "dentrooper360",
            CreatedAt = _factory.Clock.GetUtcNow(),
            LastActivityAt = _factory.Clock.GetUtcNow(),
            ExpiresAt = _factory.Clock.GetUtcNow().AddDays(90)
        };
        db.CoreSessions.Add(secondSession);
        await db.SaveChangesAsync();

        db.SessionRefreshTokens.Add(new SessionRefreshToken
        {
            Id = Guid.NewGuid(),
            TokenKind = AuthTokenKinds.CoreRefresh,
            SessionId = secondSession.Id,
            CoreSessionId = secondSession.Id,
            CustomerId = customerId,
            ProductId = "dentrooper360",
            DeviceId = Guid.NewGuid(),
            TokenHash = RefreshTokenGenerator.HashToken(RefreshTokenGenerator.GenerateOpaqueToken()),
            CreatedAt = _factory.Clock.GetUtcNow(),
            ExpiresAt = _factory.Clock.GetUtcNow().AddDays(90)
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void StartupValidation_FailsOnStartWhenJwtOptionsAreInvalid()
    {
        ConfigurationBuilder configBuilder = new();
        configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "Clinic.Api",
            ["Jwt:CoreAudience"] = "Clinic.Core",
            ["Jwt:DeviceAudience"] = "Clinic.Device",
            ["Jwt:CoreSigningKey"] = "identical-signing-key-at-least-32-bytes-long",
            ["Jwt:DeviceSigningKey"] = "identical-signing-key-at-least-32-bytes-long",
            ["Crm:BaseUrl"] = "https://crm.dentrooper.com/",
            ["Crm:ApiKey"] = FakeCrmCustomerValidationClient.ApiKey
        });
        IConfiguration configuration = configBuilder.Build();

        ServiceCollection services = new();
        services.AddApplicationSecurity(configuration);

        using ServiceProvider provider = services.BuildServiceProvider();
        IOptions<JwtOptions> options = provider.GetRequiredService<IOptions<JwtOptions>>();

        Assert.Throws<OptionsValidationException>(() => _ = options.Value);
    }

    [Fact]
    public async Task ImmediateSessionRevocation_RejectsUnexpiredJwtsForCoreDeviceAndProviderSessions()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        CoreSessionTokens core = await AuthTestSeed.IssueCoreSessionAsync(_factory.Services, user.CustomerId);
        var (device, provider) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);

        // Before revocation: Core, Device, and Provider sessions all succeed.
        var (coreBefore, _) = await CorePushHttp.GetJsonAsync(_client, "/api/sync", bearerToken: core.AccessToken);
        var (deviceBefore, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: device.AccessToken);
        var (providerBefore, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: device.AccessToken,
            providerSessionToken: provider.RawToken);
        Assert.Equal(HttpStatusCode.OK, coreBefore.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deviceBefore.StatusCode);
        Assert.Equal(HttpStatusCode.OK, providerBefore.StatusCode);

        // 1. Revoke ONLY the ProviderSession via X-Provider-Session logout -> /api/auth/me immediately returns 401,
        // while the Device JWT (10m unexpired) still succeeds on /api/auth/clinics!
        var (providerLogout, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            "{}",
            providerSessionToken: provider.RawToken);
        Assert.Equal(HttpStatusCode.NoContent, providerLogout.StatusCode);

        var (providerAfter, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: device.AccessToken,
            providerSessionToken: provider.RawToken);
        var (deviceStillActive, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: device.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, providerAfter.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deviceStillActive.StatusCode);

        // 2. Revoke DeviceSession via refresh-token logout -> unexpired 10m Device JWT immediately returns 401!
        var (deviceLogout, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{device.RefreshToken}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, deviceLogout.StatusCode);

        var (deviceAfter, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: device.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, deviceAfter.StatusCode);

        // 3. Revoke CoreSession via refresh-token logout -> unexpired 60m Core JWT immediately returns 401!
        var (coreLogout, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{core.RefreshToken}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, coreLogout.StatusCode);

        var (coreAfter, _) = await CorePushHttp.GetJsonAsync(_client, "/api/sync", bearerToken: core.AccessToken);
        var (corePushAfter, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(user.CustomerId, Guid.NewGuid(), """{ "titles": { "created": [] } }"""),
            attachCoreAuth: false,
            bearerToken: core.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, coreAfter.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, corePushAfter.StatusCode);
    }

    private string CreateHs384CoreToken(Guid customerId, Guid sessionId, string installationId)
    {
        // 48-byte key to satisfy HS384 key size while still using CoreSigningKey prefix;
        // signature & alg check must reject non-HS256 tokens.
        string keyText = TestJwt.CoreSigningKey.PadRight(48, 'x');
        SigningCredentials credentials = new(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyText)),
            SecurityAlgorithms.HmacSha384);

        DateTimeOffset now = _factory.Clock.GetUtcNow();
        JwtSecurityToken token = new(
            issuer: TestJwt.Issuer,
            audience: TestJwt.CoreAudience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, customerId.ToString("D")),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D")),
                new Claim(SecurityClaimTypes.TokenKind, AuthTokenKinds.Core),
                new Claim(SecurityClaimTypes.SessionId, sessionId.ToString("D")),
                new Claim(SecurityClaimTypes.CustomerId, customerId.ToString("D")),
                new Claim(SecurityClaimTypes.ProductId, "dentrooper360"),
                new Claim(SecurityClaimTypes.InstallationId, installationId)
            ],
            notBefore: now.AddMinutes(-1).UtcDateTime,
            expires: now.AddMinutes(60).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
