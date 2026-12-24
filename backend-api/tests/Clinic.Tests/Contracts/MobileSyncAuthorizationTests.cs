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
    public async Task MobilePull_FirstSyncWithMismatchedJwt_Returns403()
    {
        Guid bodyCustomerId = Guid.NewGuid();
        Guid claimCustomerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{bodyCustomerId}}",
              "last_pulled_at": 0
            }
            """;

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            json,
            bearerToken: CorePushHttp.IssuePairedDeviceToken(_factory, claimCustomerId, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task MobilePull_SubsequentSyncWithMismatchedJwt_Returns403()
    {
        Guid bodyCustomerId = Guid.NewGuid();
        Guid claimCustomerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{bodyCustomerId}}",
              "last_pulled_at": 1710000000000
            }
            """;

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            json,
            bearerToken: CorePushHttp.IssuePairedDeviceToken(_factory, claimCustomerId, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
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
        Guid claimCustomerId = Guid.NewGuid();
        var json = $$"""
            {
              "customer_id": "{{bodyCustomerId}}",
              "last_pulled_at": 0,
              "changes": {}
            }
            """;

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            json,
            bearerToken: CorePushHttp.IssuePairedDeviceToken(_factory, claimCustomerId, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        AuthAuditLog denied = AuthAuditTestHelpers.AssertLatestEvent(
            _factory,
            AuthAuditEventType.MobileSyncDenied,
            succeeded: false);
        Assert.Equal("customer_mismatch", denied.FailureReason);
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
