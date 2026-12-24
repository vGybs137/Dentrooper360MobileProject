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
            providerSessionToken: providerBToken);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        using (IServiceScope checkUpdateScope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = checkUpdateScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Patient patient = await db.Patients.Include(p => p.Person).SingleAsync(p => p.Id == patientId);
            Appointment appointment = await db.Appointments.SingleAsync(a => a.Id == appointmentId);

            Assert.Equal(providerA.ProviderId, patient.CreatedByProviderId);
            Assert.Equal(providerA.ProviderId, patient.Person.CreatedByProviderId);
            Assert.Equal(providerA.ProviderId, appointment.CreatedByProviderId);
            Assert.Equal(providerB.ProviderId, appointment.UpdatedByProviderId);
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
            providerSessionToken: providerBToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using IServiceScope finalScope = _factory.Services.CreateScope();
        ClinicDbContext finalDb = finalScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Appointment deletedAppointment = await finalDb.Appointments.SingleAsync(a => a.Id == appointmentId);
        Assert.Equal(providerA.ProviderId, deletedAppointment.CreatedByProviderId);
        Assert.Equal(providerB.ProviderId, deletedAppointment.DeletedByProviderId);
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
