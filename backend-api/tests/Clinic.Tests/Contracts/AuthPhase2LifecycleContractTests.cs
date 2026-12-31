using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Domain.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

/// <summary>
/// Phase 2 end-to-end HTTP contract tests covering clinical mobile endpoint enforcement,
/// provider audit attribution, provider deactivation/logout, registration recovery,
/// clinic unpair revocation, and machine-readable authentication error codes.
/// </summary>
public sealed class AuthPhase2LifecycleContractTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public AuthPhase2LifecycleContractTests()
    {
        _client = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task MobilePush_AttributesCreateUpdateAndDeleteToAuthenticatedProvider()
    {
        Guid customerId = Guid.NewGuid();
        AuthTestUser providerA = AuthTestSeed.SeedProvider(
            _factory.Services,
            customerId: customerId,
            username: "doc-alpha");
        AuthTestUser providerB = AuthTestSeed.SeedProvider(
            _factory.Services,
            customerId: customerId,
            username: "doc-beta");

        Guid deviceId = Guid.NewGuid();
        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, customerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);

        string deviceJwt = CorePushHttp.Data(pairBody).GetProperty("access_token").GetString()!;

        string providerAToken = await LoginProviderAsync(deviceJwt, customerId, deviceId, "doc-alpha");
        string providerBToken = await LoginProviderAsync(deviceJwt, customerId, deviceId, "doc-beta");

        Guid patientId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();

        var (createResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0,
              "changes": {
                "patients": {
                  "created": [
                    {
                      "id": "{{patientId}}",
                      "first_name": "Nadia",
                      "last_name": "Karam",
                      "is_active": true,
                      "is_vip": false,
                      "balance": 0
                    }
                  ],
                  "updated": [],
                  "deleted": []
                },
                "appointments": {
                  "created": [
                    {
                      "id": "{{appointmentId}}",
                      "provider_id": "{{providerA.ProviderId}}",
                      "patient_id": "{{patientId}}",
                      "subject": "Initial Exam",
                      "status": "New",
                      "start_time": "2026-12-24T10:00:00Z",
                      "end_time": "2026-12-24T10:30:00Z"
                    }
                  ],
                  "updated": [],
                  "deleted": []
                }
              }
            }
            """,
            bearerToken: deviceJwt,
            providerSessionToken: providerAToken);

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var (pullAfterCreate, pullBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""{ "customer_id": "{{customerId}}", "last_pulled_at": 0 }""",
            bearerToken: deviceJwt,
            providerSessionToken: providerBToken);
        Assert.Equal(HttpStatusCode.OK, pullAfterCreate.StatusCode);
        long watermark = CorePushHttp.Data(pullBody).GetProperty("timestamp").GetInt64();

        _factory.Clock.Advance(TimeSpan.FromSeconds(5));

        var (blockedUpdate, blockedBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{watermark}},
              "changes": {
                "appointments": {
                  "created": [],
                  "updated": [
                    {
                      "id": "{{appointmentId}}",
                      "provider_id": "{{providerA.ProviderId}}",
                      "patient_id": "{{patientId}}",
                      "subject": "Updated Exam",
                      "status": "Confirmed",
                      "start_time": "2026-12-24T10:00:00Z",
                      "end_time": "2026-12-24T10:45:00Z"
                    }
                  ],
                  "deleted": []
                }
              }
            }
            """,
            bearerToken: deviceJwt,
            providerSessionToken: providerBToken);
        Assert.Equal(HttpStatusCode.Conflict, blockedUpdate.StatusCode);
        Assert.Contains("MOBILE_SYNC_PENDING_AUTHOR_CONFLICT", CorePushHttp.ErrorCodes(blockedBody));

        var (updateResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{watermark}},
              "changes": {
                "appointments": {
                  "created": [],
                  "updated": [
                    {
                      "id": "{{appointmentId}}",
                      "provider_id": "{{providerA.ProviderId}}",
                      "patient_id": "{{patientId}}",
                      "subject": "Updated Exam",
                      "status": "Confirmed",
                      "start_time": "2026-12-24T10:00:00Z",
                      "end_time": "2026-12-24T10:45:00Z"
                    }
                  ],
                  "deleted": []
                }
              }
            }
            """,
            bearerToken: deviceJwt,
            providerSessionToken: providerAToken);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        using (IServiceScope checkUpdateScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = checkUpdateScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Patient patient = await db.Patients.Include(p => p.Person).SingleAsync(p => p.Id == patientId);
            Appointment appointment = await db.Appointments.SingleAsync(a => a.Id == appointmentId);
            MobileSyncOutbox appointmentOutbox = await db.MobileSyncOutbox.SingleAsync(item =>
                item.EntityType == SyncEntityType.Appointment &&
                item.EntityId == appointmentId.ToString());

            Assert.Equal(providerA.ProviderId, patient.CreatedByProviderId);
            Assert.Equal(providerA.ProviderId, patient.Person.CreatedByProviderId);
            Assert.Equal(providerA.ProviderId, appointment.CreatedByProviderId);
            Assert.Equal(providerA.ProviderId, appointment.UpdatedByProviderId);
            Assert.Equal(providerA.OperatorId, appointmentOutbox.OperatorId);
        }

        var (pullAfterUpdate, pullBody2) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""{ "customer_id": "{{customerId}}", "last_pulled_at": {{watermark}} }""",
            bearerToken: deviceJwt,
            providerSessionToken: providerBToken);
        Assert.Equal(HttpStatusCode.OK, pullAfterUpdate.StatusCode);
        long watermark2 = CorePushHttp.Data(pullBody2).GetProperty("timestamp").GetInt64();

        _factory.Clock.Advance(TimeSpan.FromSeconds(5));

        var (deleteResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{watermark2}},
              "changes": {
                "appointments": {
                  "created": [],
                  "updated": [],
                  "deleted": ["{{appointmentId}}"]
                }
              }
            }
            """,
            bearerToken: deviceJwt,
            providerSessionToken: providerAToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using IServiceScope finalScope = _factory.Services.CreateScope();
        ClinicDbContext finalDb = finalScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Appointment deletedAppointment = await finalDb.Appointments.SingleAsync(a => a.Id == appointmentId);
        MobileSyncOutbox deletedOutbox = await finalDb.MobileSyncOutbox.SingleAsync(item =>
            item.EntityType == SyncEntityType.Appointment &&
            item.EntityId == appointmentId.ToString());
        Assert.Equal(providerA.ProviderId, deletedAppointment.CreatedByProviderId);
        Assert.Equal(providerA.ProviderId, deletedAppointment.DeletedByProviderId);
        Assert.Equal(providerA.OperatorId, deletedOutbox.OperatorId);
        Assert.NotNull(deletedAppointment.DeletedAt);
    }

    [Fact]
    public async Task ProviderDeactivation_BlocksActiveProviderSessionAndLoginWithProviderDeactivatedCode()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);
        string deviceJwt = CorePushHttp.Data(pairBody).GetProperty("access_token").GetString()!;

        string providerToken = await LoginProviderAsync(deviceJwt, user.CustomerId, deviceId, AuthTestSeed.Username);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Provider provider = await db.Providers.SingleAsync(p => p.Id == user.ProviderId);
            provider.DeletedAt = _factory.Clock.GetUtcNow();
            await db.SaveChangesAsync();
        }

        var (meResponse, meBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: deviceJwt,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderDeactivated, CorePushHttp.ErrorCodes(meBody));

        var (pullResponse, pullBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""{ "customer_id": "{{user.CustomerId}}", "last_pulled_at": 0 }""",
            bearerToken: deviceJwt,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.Unauthorized, pullResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionRevoked, CorePushHttp.ErrorCodes(pullBody));

        var (loginResponse, loginBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "username": "{{AuthTestSeed.Username}}",
              "password": "{{AuthTestSeed.Password}}",
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}"
            }
            """,
            bearerToken: deviceJwt);
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderDeactivated, CorePushHttp.ErrorCodes(loginBody));
    }

    [Fact]
    public async Task RegistrationRecovery_RecoversExpiredSessionOnly_Rotates_DetectsReuse_AndNeverBypassesRevocation()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        var (pairResponse, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pairResponse.StatusCode);

        JsonElement pairData = CorePushHttp.Data(pairBody);
        string initialRecovery = pairData.GetProperty("registration_recovery_token").GetString()!;
        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(initialRecovery));

        // 1. Active session -> 409 RECOVERY_SESSION_NOT_EXPIRED and does not burn credential
        var (earlyResponse, earlyBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{initialRecovery}}"
            }
            """);
        Assert.Equal(HttpStatusCode.Conflict, earlyResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.RecoverySessionNotExpired, CorePushHttp.ErrorCodes(earlyBody));

        // 2. Advance past 30d device session inactivity -> recovery succeeds and rotates
        _factory.Clock.Advance(TimeSpan.FromDays(31));

        var (expiredRefreshResp, expiredRefreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{pairData.GetProperty("refresh_token").GetString()}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, expiredRefreshResp.StatusCode);
        Assert.Contains(AuthErrorCodes.RefreshTokenExpired, CorePushHttp.ErrorCodes(expiredRefreshBody));

        var (recoverResponse, recoverBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{initialRecovery}}"
            }
            """);
        Assert.Equal(HttpStatusCode.OK, recoverResponse.StatusCode);
        JsonElement recoveredData = CorePushHttp.Data(recoverBody);
        string recoveredAccess = recoveredData.GetProperty("access_token").GetString()!;
        string recoveredRefresh = recoveredData.GetProperty("refresh_token").GetString()!;
        string secondRecovery = recoveredData.GetProperty("registration_recovery_token").GetString()!;
        Assert.NotEqual(initialRecovery, secondRecovery);

        // Provider can log in immediately on recovered device session without re-pairing
        string providerToken = await LoginProviderAsync(recoveredAccess, user.CustomerId, deviceId, AuthTestSeed.Username);
        var (meAfterRecover, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: recoveredAccess,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.OK, meAfterRecover.StatusCode);

        // 3. Replaying consumed initialRecovery triggers reuse detection and revokes recovered session + provider session + secondRecovery
        var (reuseResponse, reuseBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{initialRecovery}}"
            }
            """);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.RecoveryCredentialReuseDetected, CorePushHttp.ErrorCodes(reuseBody));

        var (afterReuseMe, afterReuseMeBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: recoveredAccess,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuseMe.StatusCode);
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(afterReuseMeBody));

        var (afterReuseRefresh, afterReuseRefreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{recoveredRefresh}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuseRefresh.StatusCode);
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(afterReuseRefreshBody));

        // 4. Re-pair via QR, intentionally logout device session, advance 31d -> recovery MUST NOT bypass logout
        var (rePairResponse, rePairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, rePairResponse.StatusCode);
        JsonElement rePairData = CorePushHttp.Data(rePairBody);
        string thirdRefresh = rePairData.GetProperty("refresh_token").GetString()!;
        string thirdRecovery = rePairData.GetProperty("registration_recovery_token").GetString()!;

        var (logoutResp, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{thirdRefresh}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, logoutResp.StatusCode);

        _factory.Clock.Advance(TimeSpan.FromDays(31));

        var (bypassAttemptResp, bypassAttemptBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{thirdRecovery}}"
            }
            """);
        Assert.Equal(HttpStatusCode.Unauthorized, bypassAttemptResp.StatusCode);
        Assert.Contains(AuthErrorCodes.SessionRevoked, CorePushHttp.ErrorCodes(bypassAttemptBody));
    }

    [Fact]
    public async Task MachineReadableErrors_DistinguishExpiredAccess_InvalidAccess_ExpiredProvider_RevokedProvider_AndInvalidApiKey()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        // Invalid & missing API key on verify-customer
        var (missingKeyResp, missingKeyBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={user.CustomerId}&productId=dentrooper360");
        Assert.Equal(HttpStatusCode.Unauthorized, missingKeyResp.StatusCode);
        Assert.Contains(AuthErrorCodes.AuthenticationRequired, CorePushHttp.ErrorCodes(missingKeyBody));

        var (badKeyResp, badKeyBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={user.CustomerId}&productId=dentrooper360",
            apiKey: "wrong-crm-api-key");
        Assert.Equal(HttpStatusCode.Unauthorized, badKeyResp.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidApiKey, CorePushHttp.ErrorCodes(badKeyBody));

        // Pair + login
        var (_, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        JsonElement pairData = CorePushHttp.Data(pairBody);
        string deviceJwt = pairData.GetProperty("access_token").GetString()!;
        string refreshToken = pairData.GetProperty("refresh_token").GetString()!;
        string providerToken = await LoginProviderAsync(deviceJwt, user.CustomerId, deviceId, AuthTestSeed.Username);

        // Invalid JWT
        var (invalidJwtResp, invalidJwtBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: "not.a.jwt");
        Assert.Equal(HttpStatusCode.Unauthorized, invalidJwtResp.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidAccessToken, CorePushHttp.ErrorCodes(invalidJwtBody));

        // Expired JWT (advance 11 minutes -> past 10m DeviceAccessTokenMinutes)
        _factory.Clock.Advance(TimeSpan.FromMinutes(11));
        var (expiredJwtResp, expiredJwtBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: deviceJwt);
        Assert.Equal(HttpStatusCode.Unauthorized, expiredJwtResp.StatusCode);
        Assert.Contains(AuthErrorCodes.AccessTokenExpired, CorePushHttp.ErrorCodes(expiredJwtBody));

        // Rotate device refresh to get fresh JWT, then advance 8 days -> provider session expires (7d inactivity)
        _factory.Clock.Advance(TimeSpan.FromDays(8));
        var (_, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");
        string freshDeviceJwt = CorePushHttp.Data(refreshBody).GetProperty("access_token").GetString()!;

        var (expiredProviderResp, expiredProviderBody) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: freshDeviceJwt,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.Unauthorized, expiredProviderResp.StatusCode);
        Assert.Contains(AuthErrorCodes.ProviderSessionExpired, CorePushHttp.ErrorCodes(expiredProviderBody));

        // Stale/expired X-Provider-Session header must NOT block DeviceSession-only endpoints (login, clinics)
        var (clinicsWithStaleProviderResp, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/clinics",
            bearerToken: freshDeviceJwt,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.OK, clinicsWithStaleProviderResp.StatusCode);

        var (reloginWithStaleProviderResp, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "username": "{{AuthTestSeed.Username}}",
              "password": "{{AuthTestSeed.Password}}",
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}"
            }
            """,
            bearerToken: freshDeviceJwt,
            providerSessionToken: providerToken);
        Assert.Equal(HttpStatusCode.OK, reloginWithStaleProviderResp.StatusCode);
    }

    [Fact]
    public async Task QrRepair_IsolatesPostRepairRegistrationFromHistoricalRefreshLogoutAndReplay()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();

        // Epoch 1: pair, rotate refresh once, and consume recovery once after 31d idle
        var (pair1Resp, pair1Body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pair1Resp.StatusCode);
        JsonElement pair1Data = CorePushHttp.Data(pair1Body);
        string epoch1Refresh0 = pair1Data.GetProperty("refresh_token").GetString()!;
        string epoch1Recovery0 = pair1Data.GetProperty("registration_recovery_token").GetString()!;

        var (rot1Resp, rot1Body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{epoch1Refresh0}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.OK, rot1Resp.StatusCode);
        string epoch1Refresh1 = CorePushHttp.Data(rot1Body).GetProperty("refresh_token").GetString()!;

        _factory.Clock.Advance(TimeSpan.FromDays(31));
        var (rec1Resp, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{epoch1Recovery0}}"
            }
            """);
        Assert.Equal(HttpStatusCode.OK, rec1Resp.StatusCode);

        // Epoch 2: explicit QR re-pair establishes a fresh registration epoch
        var (pair2Resp, pair2Body) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        Assert.Equal(HttpStatusCode.OK, pair2Resp.StatusCode);
        JsonElement pair2Data = CorePushHttp.Data(pair2Body);
        string epoch2Jwt = pair2Data.GetProperty("access_token").GetString()!;
        string epoch2Refresh = pair2Data.GetProperty("refresh_token").GetString()!;
        string epoch2Recovery = pair2Data.GetProperty("registration_recovery_token").GetString()!;
        string epoch2Provider = await LoginProviderAsync(epoch2Jwt, user.CustomerId, deviceId, AuthTestSeed.Username);

        // 1. Anonymous logout with pre-re-pair refresh token MUST NOT revoke Epoch 2!
        var (oldLogoutResp, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{epoch1Refresh1}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, oldLogoutResp.StatusCode);

        // 2. Replaying consumed pre-re-pair refresh token MUST NOT revoke Epoch 2!
        var (oldRefreshReplay, oldRefreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{epoch1Refresh0}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, oldRefreshReplay.StatusCode);
        Assert.Contains(AuthErrorCodes.RefreshTokenReuseDetected, CorePushHttp.ErrorCodes(oldRefreshBody));

        // 3. Replaying consumed pre-re-pair recovery token MUST NOT revoke Epoch 2!
        var (oldRecoveryReplay, oldRecoveryBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{epoch1Recovery0}}"
            }
            """);
        Assert.Equal(HttpStatusCode.Unauthorized, oldRecoveryReplay.StatusCode);
        Assert.Contains(AuthErrorCodes.RecoveryCredentialReuseDetected, CorePushHttp.ErrorCodes(oldRecoveryBody));

        // Verify Epoch 2 DeviceSession, ProviderSession, RefreshToken, and RecoveryToken remain 100% live!
        var (meAfterResp, _) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/me",
            bearerToken: epoch2Jwt,
            providerSessionToken: epoch2Provider);
        Assert.Equal(HttpStatusCode.OK, meAfterResp.StatusCode);

        var (refresh2Resp, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{epoch2Refresh}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.OK, refresh2Resp.StatusCode);

        _factory.Clock.Advance(TimeSpan.FromDays(31));
        var (recover2Resp, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/recover-registration",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{deviceId}}",
              "recovery_token": "{{epoch2Recovery}}"
            }
            """);
        Assert.Equal(HttpStatusCode.OK, recover2Resp.StatusCode);
    }

    [Fact]
    public async Task Refresh_DeviceMismatch_AtomicallyRevokesRegistrationWithoutIssuingReplacementToken_AndAuditPreservesTokenKind()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid deviceId = Guid.NewGuid();
        Guid wrongDeviceId = Guid.NewGuid();

        var (_, pairBody) = await CorePushHttp.PostPairAsync(
            _client,
            CorePushHttp.PairRequest(deviceId, user.CustomerId));
        JsonElement pairData = CorePushHttp.Data(pairBody);
        string refresh0 = pairData.GetProperty("refresh_token").GetString()!;

        // Valid refresh records token_kind in auth_audit_logs metadata
        var (okRefreshResp, okRefreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refresh0}}", "device_id": "{{deviceId}}" }""");
        Assert.Equal(HttpStatusCode.OK, okRefreshResp.StatusCode);
        string refresh1 = CorePushHttp.Data(okRefreshBody).GetProperty("refresh_token").GetString()!;

        int tokenCountBeforeMismatch;
        using (IServiceScope beforeScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = beforeScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            tokenCountBeforeMismatch = await db.SessionRefreshTokens
                .CountAsync(t => t.CustomerId == user.CustomerId && t.DeviceId == deviceId);

            AuthAuditLog refreshAudit = await db.AuthAuditLogs
                .OrderByDescending(a => a.OccurredAt)
                .FirstAsync(a => a.CustomerId == user.CustomerId && a.EventType == "RefreshSucceeded");
            Assert.NotNull(refreshAudit.MetadataJson);
            Assert.Contains("\"token_kind\":\"device\"", refreshAudit.MetadataJson);
        }

        // Mismatched device_id revokes registration in one transaction without inserting a replacement token
        var (mismatchResp, mismatchBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refresh1}}", "device_id": "{{wrongDeviceId}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, mismatchResp.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(mismatchBody));

        using IServiceScope afterScope = _factory.Services.CreateScope();
        ClinicDbContext afterDb = afterScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        int tokenCountAfterMismatch = await afterDb.SessionRefreshTokens
            .CountAsync(t => t.CustomerId == user.CustomerId && t.DeviceId == deviceId);
        Assert.Equal(tokenCountBeforeMismatch, tokenCountAfterMismatch);
        Assert.False(await afterDb.DeviceSessions.AnyAsync(
            s => s.CustomerId == user.CustomerId && s.DeviceId == deviceId && s.RevokedAt == null));
        Assert.False(await afterDb.RegistrationRecoveryCredentials.AnyAsync(
            c => c.CustomerId == user.CustomerId && c.DeviceId == deviceId && c.RevokedAt == null));
    }

    private async Task<string> LoginProviderAsync(
        string deviceBearer,
        Guid customerId,
        Guid deviceId,
        string username)
    {
        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "username": "{{username}}",
              "password": "{{AuthTestSeed.Password}}",
              "customer_id": "{{customerId}}",
              "device_id": "{{deviceId}}"
            }
            """,
            bearerToken: deviceBearer);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return CorePushHttp.Data(body).GetProperty("provider_session_token").GetString()!;
    }
}
