using System.Net;
using System.Text.Json;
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
    public async Task Clinics_WithoutMembershipRows_ReturnsSyntheticSingleClinic()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        string accessToken = await LoginAccessTokenAsync(user.CustomerId);

        var (response, body) = await CorePushHttp.GetJsonAsync(_client, "/api/auth/clinics", accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal(user.CustomerId.ToString(), data.GetProperty("active_customer_id").GetString());

        JsonElement clinics = data.GetProperty("clinics");
        Assert.Equal(1, clinics.GetArrayLength());
        Assert.Equal(user.CustomerId.ToString(), clinics[0].GetProperty("customer_id").GetString());
        Assert.Equal(user.ProviderId, clinics[0].GetProperty("provider_id").GetString());
        Assert.Equal("full_clinic", clinics[0].GetProperty("sync_scope").GetString());
        Assert.Equal(1, clinics[0].GetProperty("scope_version").GetInt32());
    }

    [Fact]
    public async Task SwitchClinic_WithLinkedMembership_IssuesTokenForTargetCustomer()
    {
        (AuthTestUser clinicA, AuthTestUser clinicB) = SeedLinkedProviders();
        string accessToken = await LoginAccessTokenAsync(clinicA.CustomerId);
        string refreshToken = await LoginRefreshTokenAsync(clinicA.CustomerId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{clinicB.CustomerId}}",
              "refresh_token": "{{refreshToken}}"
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
    }

    [Fact]
    public async Task SwitchClinic_WithoutMembership_Returns403()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory);
        string accessToken = await LoginAccessTokenAsync(user.CustomerId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/switch-clinic",
            $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}"
            }
            """,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(AuthErrorCodes.ClinicSwitchForbidden, CorePushHttp.ErrorCodes(body));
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

    private async Task<string> LoginAccessTokenAsync(Guid customerId)
    {
        var (_, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "username": "{{AuthTestSeed.Username}}",
              "password": "{{AuthTestSeed.Password}}"
            }
            """);

        return CorePushHttp.Data(body).GetProperty("access_token").GetString()!;
    }

    private async Task<string> LoginRefreshTokenAsync(Guid customerId)
    {
        var (_, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/login",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "username": "{{AuthTestSeed.Username}}",
              "password": "{{AuthTestSeed.Password}}"
            }
            """);

        return CorePushHttp.Data(body).GetProperty("refresh_token").GetString()!;
    }
}
