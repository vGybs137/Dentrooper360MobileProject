using System.Net;
using Clinic.Application.Security.Audit;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobileSyncAuthorizationTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MobileSyncAuthorizationTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task MobilePull_FirstSyncWithoutJwt_Returns401()
    {
        Guid customerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0
            }
            """;

        var (response, _) = await CorePushHttp.PostMobilePullAsync(_client, json, attachAuth: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MobilePull_FirstSyncWithJwt_Returns200()
    {
        Guid customerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0
            }
            """;

        var (response, _) = await CorePushHttp.PostMobilePullAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MobilePull_SubsequentSyncWithoutJwt_Returns401()
    {
        Guid customerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 1710000000000
            }
            """;

        var (response, _) = await CorePushHttp.PostMobilePullAsync(_client, json, attachAuth: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MobilePull_SubsequentSyncWithJwt_Returns200()
    {
        Guid customerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 1710000000000
            }
            """;

        var (response, _) = await CorePushHttp.PostMobilePullAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MobilePull_WithDeviceJwtButWithoutProviderSession_Returns401ProviderSessionRequired()
    {
        Guid customerId = Guid.NewGuid();
        string deviceAccessToken = CorePushHttp.IssuePairedDeviceToken(_factory, customerId, Guid.NewGuid());
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0
            }
            """;

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            json,
            bearerToken: deviceAccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(Clinic.Contracts.Auth.AuthErrorCodes.ProviderSessionRequired, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task MobilePush_WithDeviceJwtButWithoutProviderSession_Returns401ProviderSessionRequired()
    {
        Guid customerId = Guid.NewGuid();
        string deviceAccessToken = CorePushHttp.IssuePairedDeviceToken(_factory, customerId, Guid.NewGuid());
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0,
              "changes": {}
            }
            """;

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            json,
            bearerToken: deviceAccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(Clinic.Contracts.Auth.AuthErrorCodes.ProviderSessionRequired, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task MobilePatientPhotos_WithDeviceJwtButWithoutProviderSession_Returns401ProviderSessionRequired()
    {
        Guid customerId = Guid.NewGuid();
        string deviceAccessToken = CorePushHttp.IssuePairedDeviceToken(_factory, customerId, Guid.NewGuid());
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "limit": 10
            }
            """;

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/patient-photos",
            json,
            bearerToken: deviceAccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(Clinic.Contracts.Auth.AuthErrorCodes.ProviderSessionRequired, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task MobilePull_FirstSyncWithMismatchedJwt_Returns403()
    {
        Guid bodyCustomerId = Guid.NewGuid();
        Guid claimCustomerId = Guid.NewGuid();
        (string accessToken, string providerSessionToken) =
            CorePushHttp.IssueMobileSyncCredentials(_factory, claimCustomerId, Guid.NewGuid());
        var json = $$"""
            {
              "customer_id": "{{bodyCustomerId}}",
              "last_pulled_at": 0
            }
            """;

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            json,
            bearerToken: accessToken,
            providerSessionToken: providerSessionToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(Clinic.Contracts.Auth.AuthErrorCodes.CustomerMismatch, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task MobilePull_SubsequentSyncWithMismatchedJwt_Returns403()
    {
        Guid bodyCustomerId = Guid.NewGuid();
        Guid claimCustomerId = Guid.NewGuid();
        (string accessToken, string providerSessionToken) =
            CorePushHttp.IssueMobileSyncCredentials(_factory, claimCustomerId, Guid.NewGuid());
        var json = $$"""
            {
              "customer_id": "{{bodyCustomerId}}",
              "last_pulled_at": 1710000000000
            }
            """;

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            json,
            bearerToken: accessToken,
            providerSessionToken: providerSessionToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(Clinic.Contracts.Auth.AuthErrorCodes.CustomerMismatch, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task MobilePush_WithoutJwt_Returns401()
    {
        Guid customerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0,
              "changes": {}
            }
            """;

        var (response, _) = await CorePushHttp.PostMobilePushAsync(_client, json, attachAuth: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MobilePush_WithMismatchedJwt_Returns403()
    {
        Guid bodyCustomerId = Guid.NewGuid();
        AuthTestUser claimUser = AuthTestSeed.SeedProvider(_factory);
        var (deviceSession, providerSession) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory,
            claimUser.CustomerId,
            Guid.NewGuid());
        var json = $$"""
            {
              "customer_id": "{{bodyCustomerId}}",
              "last_pulled_at": 0,
              "changes": {}
            }
            """;

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            json,
            bearerToken: deviceSession.AccessToken,
            providerSessionToken: providerSession.RawToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(Clinic.Contracts.Auth.AuthErrorCodes.CustomerMismatch, CorePushHttp.ErrorCodes(body));

        AuthAuditLog denied = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.MobileSyncDenied,
            succeeded: false);
        Assert.Equal("customer_mismatch", denied.FailureReason);
        Assert.Equal(claimUser.OperatorId, denied.OperatorId);
        Assert.Equal(claimUser.ProviderId, denied.ProviderId);
    }

    [Fact]
    public async Task CorePush_WithoutJwt_Returns401()
    {
        var json = CorePushHttp.PushRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(_client, json, attachCoreAuth: false);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CorePush_WithCoreJwt_Returns200()
    {
        var json = CorePushHttp.PushRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CorePush_WithMobileJwt_Returns401()
    {
        Guid customerId = Guid.NewGuid();
        var json = CorePushHttp.PushRequest(
            customerId,
            Guid.NewGuid(),
            """{ "titles": { "created": [] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            json,
            attachCoreAuth: false,
            bearerToken: CorePushHttp.IssuePairedDeviceToken(_factory, customerId, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
