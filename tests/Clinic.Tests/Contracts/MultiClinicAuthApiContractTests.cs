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
    public async Task SwitchClinic_WithLinkedMembership_IssuesTokenForTargetCustomer()
    {
        (AuthTestUser clinicA, AuthTestUser clinicB) = SeedLinkedProviders();
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, clinicA.CustomerId);
        AuthTestSeed.SeedDevicePairing(
            _factory,
            clinicB.CustomerId,
            pairing.DeviceId,
            pairing.ApiKey);

        string accessToken = await LoginAccessTokenAsync(clinicA.CustomerId, pairing.DeviceId);
        string refreshToken = await LoginRefreshTokenAsync(clinicA.CustomerId, pairing.DeviceId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{clinicB.CustomerId}}",
              "refresh_token": "{{refreshToken}}",
              "device_id": "{{pairing.DeviceId}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = CorePushHttp.Data(body);
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("access_token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("refresh_token").GetString()));

        JsonElement user = data.GetProperty("user");
        Assert.Equal(clinicB.ProviderId, user.GetProperty("id").GetString());
        Assert.Equal(clinicB.CustomerId.ToString(), user.GetProperty("customer_id").GetString());
        Assert.Equal("provider_panel", user.GetProperty("sync_scope").GetString());
        Assert.Equal("PROVIDER", user.GetProperty("role_name").GetString());
        Assert.Equal(2, user.GetProperty("scope_version").GetInt32());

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
        string accessToken = await LoginAccessTokenAsync(user.CustomerId, pairing.DeviceId);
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
        string accessToken = await LoginAccessTokenAsync(user.CustomerId, pairing.DeviceId);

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
    public async Task UnpairClinic_RemovesPairingAndReturns204()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        DevicePairingSeed pairing = AuthTestSeed.SeedDevicePairing(_factory, user.CustomerId);
        string accessToken = await LoginAccessTokenAsync(user.CustomerId, pairing.DeviceId);
        string refreshToken = await LoginRefreshTokenAsync(user.CustomerId, pairing.DeviceId);

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/unpair-clinic",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "device_id": "{{pairing.DeviceId}}",
              "refresh_token": "{{refreshToken}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var (clinicsResponse, clinicsBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/clinics?device_id={pairing.DeviceId}",
            accessToken);
        Assert.Equal(HttpStatusCode.OK, clinicsResponse.StatusCode);
        Assert.Equal(0, CorePushHttp.Data(clinicsBody).GetProperty("clinics").GetArrayLength());
    }

    [Fact]
    public async Task Pull_EchoesAppliedSyncScopeFromMembership()
    {
        (AuthTestUser clinicA, AuthTestUser clinicB) = SeedLinkedProviders();
        string accessToken = await LoginAccessTokenAsync(clinicB.CustomerId);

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
        Assert.Equal("provider_panel", data.GetProperty("appliedSyncScope").GetString());
        Assert.Equal(2, data.GetProperty("scopeVersion").GetInt32());
        Assert.True(data.GetProperty("timestamp").GetInt64() > 0);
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

    private async Task<string> LoginAccessTokenAsync(Guid customerId, Guid? deviceId = null)
    {
        var (_, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(customerId, deviceId));

        return CorePushHttp.Data(body).GetProperty("access_token").GetString()!;
    }

    private async Task<string> LoginRefreshTokenAsync(Guid customerId, Guid? deviceId = null)
    {
        var (_, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            LoginJson(customerId, deviceId));

        return CorePushHttp.Data(body).GetProperty("refresh_token").GetString()!;
    }

    private static string LoginJson(Guid customerId, Guid? deviceId) =>
        deviceId is { } id
            ? $$"""
            {
              "customer_id": "{{customerId}}",
              "username": "{{AuthTestSeed.Username}}",
              "password": "{{AuthTestSeed.Password}}",
              "device_id": "{{id}}"
            }
            """
            : $$"""
            {
              "customer_id": "{{customerId}}",
              "username": "{{AuthTestSeed.Username}}",
              "password": "{{AuthTestSeed.Password}}"
            }
            """;
}
