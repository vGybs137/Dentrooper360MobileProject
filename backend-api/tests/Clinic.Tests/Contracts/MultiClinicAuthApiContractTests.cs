using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Audit;
using Clinic.Contracts.Auth;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MultiClinicAuthApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MultiClinicAuthApiContractTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Clinics_WithDeviceId_ReturnsOnlyPairedMemberships()
    {
        (AuthTestUser clinicA, AuthTestUser clinicB) = SeedLinkedProviders();
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, clinicA.CustomerId);
        AuthTestSeed.SeedDevicePairing(
            _factory,
            clinicB.CustomerId,
            pairing.DeviceId,
            pairing.ApiKey);

        string accessToken = await LoginAccessTokenAsync(clinicA.CustomerId, pairing.DeviceId);

        var (response, body) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/clinics?device_id={pairing.DeviceId}",
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement clinics = CorePushHttp.Data(body).GetProperty("clinics");
        Assert.Equal(2, clinics.GetArrayLength());
    }

    [Fact]
    public async Task Clinics_WithDeviceId_ExcludesUnpairedMembership()
    {
        (AuthTestUser clinicA, AuthTestUser clinicB) = SeedLinkedProviders();
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, clinicA.CustomerId);
        string accessToken = await LoginAccessTokenAsync(clinicA.CustomerId, pairing.DeviceId);

        var (response, body) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/clinics?device_id={pairing.DeviceId}",
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement clinics = CorePushHttp.Data(body).GetProperty("clinics");
        Assert.Equal(1, clinics.GetArrayLength());
        Assert.Equal(clinicA.CustomerId.ToString(), clinics[0].GetProperty("customer_id").GetString());
        Assert.DoesNotContain(
            clinics.EnumerateArray().Select(item => item.GetProperty("customer_id").GetString()),
            id => id == clinicB.CustomerId.ToString());
    }

    [Fact]
    public async Task Clinics_DeviceSession_ReturnsOnlyThatDevicesPairings()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(_factory);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(_factory);
        AuthTestUser clinicC = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, clinicA.CustomerId);
        AuthTestSeed.SeedDevicePairing(_factory, clinicB.CustomerId, pairing.DeviceId);
        DevicePairingSeed otherDevice = AuthTestSeed.SeedDevicePairing(_factory, clinicC.CustomerId);
        string accessToken = TestJwt.CreateDevice(clinicA.CustomerId, pairing.DeviceId);

        var (response, body) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/clinics?device_id={pairing.DeviceId}",
            accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal(clinicA.CustomerId.ToString(), data.GetProperty("active_customer_id").GetString());
        string[] ownIds = ClinicIds(data);
        Assert.Equal(2, ownIds.Length);
        Assert.Contains(clinicA.CustomerId.ToString(), ownIds);
        Assert.Contains(clinicB.CustomerId.ToString(), ownIds);
        Assert.DoesNotContain(clinicC.CustomerId.ToString(), ownIds);
        JsonElement membership = data.GetProperty("clinics").EnumerateArray().First();
        Assert.Equal(string.Empty, membership.GetProperty("provider_id").GetString());
        Assert.Equal("full_clinic", membership.GetProperty("sync_scope").GetString());
        Assert.True(membership.GetProperty("is_active").GetBoolean());
        Assert.False(
            membership.TryGetProperty("clinic_display_name", out JsonElement displayName) &&
            displayName.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined);

        var (mismatchedResponse, mismatchedBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/clinics?device_id={otherDevice.DeviceId}",
            accessToken);

        Assert.Equal(HttpStatusCode.OK, mismatchedResponse.StatusCode);
        string[] ignoredIds = ClinicIds(CorePushHttp.Data(mismatchedBody));
        Assert.Equal(ownIds, ignoredIds);
        Assert.DoesNotContain(clinicC.CustomerId.ToString(), ignoredIds);
    }

    [Fact]
    public async Task SwitchClinic_WithLinkedMembership_IssuesTokenForTargetCustomer()
    {
        (AuthTestUser clinicA, AuthTestUser clinicB) = SeedLinkedProviders();
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, clinicA.CustomerId);
        AuthTestSeed.SeedDevicePairing(
            _factory,
            clinicB.CustomerId,
            pairing.DeviceId,
            pairing.ApiKey);

        string accessToken = TestJwt.CreateDevice(clinicA.CustomerId, pairing.DeviceId);
        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{clinicB.CustomerId}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = CorePushHttp.Data(body);
        string accessTokenValue = data.GetProperty("access_token").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(accessTokenValue));
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("refresh_token").GetString()));
        Assert.False(data.TryGetProperty("user", out _));

        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(accessTokenValue);
        Assert.Equal(AuthTokenKinds.Device, jwt.Claims.Single(claim => claim.Type == "token_kind").Value);
        Assert.Equal(clinicB.CustomerId.ToString("D"), jwt.Claims.Single(claim => claim.Type == "customer_id").Value);
        Assert.Equal(pairing.DeviceId.ToString("D"), jwt.Claims.Single(claim => claim.Type == "device_id").Value);
        Assert.Equal("dentrooper360", jwt.Claims.Single(claim => claim.Type == "product_id").Value);

        AuthAuditLog audit = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.ClinicSwitchSucceeded,
            succeeded: true);
        Assert.Equal(clinicA.CustomerId, audit.FromCustomerId);
        Assert.Equal(clinicB.CustomerId, audit.ToCustomerId);
        Assert.Equal(clinicB.CustomerId, audit.CustomerId);
    }

    [Fact]
    public async Task SwitchClinic_Failed_PersistsClinicSwitchFailedAudit()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);
        string accessToken = TestJwt.CreateDevice(user.CustomerId, pairing.DeviceId);
        Guid unknownClinic = Guid.NewGuid();

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{unknownClinic}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceNotPaired, CorePushHttp.ErrorCodes(body));

        AuthAuditLog audit = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.ClinicSwitchFailed,
            succeeded: false);
        Assert.Equal(AuthErrorCodes.DeviceNotPaired, audit.FailureReason);
    }

    [Fact]
    public async Task SwitchClinic_WithoutDeviceId_Returns422()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        string accessToken = await LoginAccessTokenAsync(user.CustomerId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("SWITCH_DEVICE_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task SwitchClinic_WithoutMembership_Returns403()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);
        string accessToken = TestJwt.CreateDevice(user.CustomerId, pairing.DeviceId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceNotPaired, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task UnpairClinic_DeviceSession_RemovesOwnPairingAndReturns204()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);
        string accessToken = TestJwt.CreateDevice(user.CustomerId, pairing.DeviceId);

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/unpair-clinic",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(PairingExists(pairing.DeviceId, user.CustomerId));

        AuthAuditLog audit = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.ClinicRemoved,
            succeeded: true);
        Assert.Null(audit.ProviderId);
        Assert.Equal(user.CustomerId, audit.CustomerId);
    }

    [Fact]
    public async Task UnpairClinic_OtherDevice_Returns403AndKeepsPairing()
    {
        AuthTestUser caller = AuthTestSeed.SeedProvider(_factory);
        AuthTestUser victim = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed callerPairing = AuthTestSeed.SeedDevicePairing(_factory, caller.CustomerId);
        DevicePairingSeed victimPairing = AuthTestSeed.SeedDevicePairing(_factory, victim.CustomerId);
        string accessToken = TestJwt.CreateDevice(caller.CustomerId, callerPairing.DeviceId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/unpair-clinic",
            $$"""
            {
              "customer_id": "{{victim.CustomerId}}",
              "device_id": "{{victimPairing.DeviceId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceSessionMismatch, CorePushHttp.ErrorCodes(body));
        Assert.True(PairingExists(victimPairing.DeviceId, victim.CustomerId));
        Assert.True(PairingExists(callerPairing.DeviceId, caller.CustomerId));
    }

    [Fact]
    public async Task UnpairClinic_OtherCustomer_Returns401AndKeepsPairing()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(_factory);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, clinicA.CustomerId);
        AuthTestSeed.SeedDevicePairing(_factory, clinicB.CustomerId, pairing.DeviceId);
        string accessToken = TestJwt.CreateDevice(clinicA.CustomerId, pairing.DeviceId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/unpair-clinic",
            $$"""
            {
              "customer_id": "{{clinicB.CustomerId}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.DeviceNotPaired, CorePushHttp.ErrorCodes(body));
        Assert.True(PairingExists(pairing.DeviceId, clinicB.CustomerId));
        Assert.True(PairingExists(pairing.DeviceId, clinicA.CustomerId));
    }

    [Fact]
    public async Task UnpairClinic_AlreadyRemoved_Returns404()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);
        string accessToken = TestJwt.CreateDevice(user.CustomerId, pairing.DeviceId);
        string payload = $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """;

        var (removed, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/unpair-clinic",
            payload,
            bearerToken: accessToken);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/unpair-clinic",
            payload,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains(AuthErrorCodes.ClinicNotPairedOnDevice, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Pull_DeviceSession_AppliesFullClinicScope()
    {
        (AuthTestUser clinicA, AuthTestUser clinicB) = SeedLinkedProviders();
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, clinicB.CustomerId);
        string accessToken = TestJwt.CreateDevice(clinicB.CustomerId, pairing.DeviceId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""
            {
              "customer_id": "{{clinicB.CustomerId}}",
              "last_pulled_at": 0
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal("full_clinic", data.GetProperty("appliedSyncScope").GetString());
        Assert.Equal(1, data.GetProperty("scopeVersion").GetInt32());
        Assert.True(data.GetProperty("timestamp").GetInt64() > 0);
    }

    [Fact]
    public async Task Pull_UnpairedDeviceSession_Returns403()
    {
        AuthTestUser clinic = AuthTestSeed.SeedProvider(_factory);
        string accessToken = TestJwt.CreateDevice(clinic.CustomerId, Guid.NewGuid());

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""
            {
              "customer_id": "{{clinic.CustomerId}}",
              "last_pulled_at": 0
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        AuthAuditLog denied = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.MobileSyncDenied,
            succeeded: false);
        Assert.Equal("device_not_paired", denied.FailureReason);
    }

    [Fact]
    public async Task Push_UnpairedDeviceSession_Returns403()
    {
        AuthTestUser clinic = AuthTestSeed.SeedProvider(_factory);
        string accessToken = TestJwt.CreateDevice(clinic.CustomerId, Guid.NewGuid());

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{clinic.CustomerId}}",
              "last_pulled_at": 0,
              "changes": {}
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        AuthAuditLog denied = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.MobileSyncDenied,
            succeeded: false);
        Assert.Equal("device_not_paired", denied.FailureReason);
    }

    private (AuthTestUser ClinicA, AuthTestUser ClinicB) SeedLinkedProviders()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(
            _factory,
            roleId: Clinic.Domain.Auth.ProviderRoleIds.Reception);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(
            _factory,
            roleId: Clinic.Domain.Auth.ProviderRoleIds.Provider);
        Guid accountId = Guid.NewGuid();
        DateTimeOffset now = DateTimeOffset.UtcNow;

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        db.ProviderClinicMemberships.AddRange(
            new ProviderClinicMembership
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                CustomerId = clinicA.CustomerId,
                ProviderId = clinicA.ProviderId,
                ClinicDisplayName = "Clinic A",
                SyncScope = MobileSyncScope.FullClinic,
                ScopeVersion = 1,
                IsActive = true,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            },
            new ProviderClinicMembership
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                CustomerId = clinicB.CustomerId,
                ProviderId = clinicB.ProviderId,
                ClinicDisplayName = "Clinic B",
                SyncScope = MobileSyncScope.ProviderPanel,
                ScopeVersion = 2,
                IsActive = true,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            });

        db.SaveChanges();
        return (clinicA, clinicB);
    }

    private static string[] ClinicIds(JsonElement data) =>
        data.GetProperty("clinics")
            .EnumerateArray()
            .Select(item => item.GetProperty("customer_id").GetString()!)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

    private bool PairingExists(Guid deviceId, Guid customerId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        return db.DevicePairings.Any(item => item.DeviceId == deviceId && item.CustomerId == customerId);
    }

    private Task<string> LoginAccessTokenAsync(Guid customerId, Guid? deviceId = null) =>
        AuthTestSeed.IssueProviderAccessTokenAsync(_factory, customerId, deviceId);
}
