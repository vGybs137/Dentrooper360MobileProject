using System.Net;
using System.Text.Json;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class MobilePushEngineTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MobilePushEngineTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Push_CreateLocation_ThenPullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        string locationCoreId = UniqueCoreId();
        string locationId = ExpectedCompositeId(customerId, locationCoreId);

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "locations": {
                "created": [{
                  "id": "{{locationId}}",
                  "name_en": "mobile branch"
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement locations = Changes(pullBody).GetProperty("locations");
        Assert.Equal(1, locations.GetProperty("created").GetArrayLength());
        Assert.Equal("Mobile branch", locations.GetProperty("created")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Push_CreateExistingLocation_UpdatesWithoutError()
    {
        Guid customerId = Guid.NewGuid();
        string locationCoreId = UniqueCoreId();
        string locationId = ExpectedCompositeId(customerId, locationCoreId);

        await PushLocation(customerId, locationCoreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (response, _) = await MobilePush(
            customerId,
            timestamp,
            $$"""
            {
              "locations": {
                "created": [{
                  "id": "{{locationId}}",
                  "name_en": "mobile rename"
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement locations = Changes(secondPull).GetProperty("locations");
        Assert.Equal(1, locations.GetProperty("updated").GetArrayLength());
        Assert.Equal("Mobile rename", locations.GetProperty("updated")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Push_UpdateMissingLocation_CreatesIt()
    {
        Guid customerId = Guid.NewGuid();
        string locationCoreId = UniqueCoreId();
        string locationId = ExpectedCompositeId(customerId, locationCoreId);

        var (response, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "locations": {
                "created": [],
                "updated": [{
                  "id": "{{locationId}}",
                  "name_en": "new wing"
                }],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement locations = Changes(pullBody).GetProperty("locations");
        Assert.Equal(1, locations.GetProperty("created").GetArrayLength());
        Assert.Equal("New wing", locations.GetProperty("created")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Push_DeleteMissingLocation_Succeeds()
    {
        Guid customerId = Guid.NewGuid();
        string locationId = ExpectedCompositeId(customerId, UniqueCoreId());

        var (response, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "locations": {
                "created": [],
                "updated": [],
                "deleted": ["{{locationId}}"]
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Push_WhenServerNewer_Returns409Conflict()
    {
        Guid customerId = Guid.NewGuid();
        string locationCoreId = UniqueCoreId();
        string locationId = ExpectedCompositeId(customerId, locationCoreId);

        await PushLocation(customerId, locationCoreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushLocationUpdate(customerId, locationCoreId, "server edit");

        var (response, body) = await MobilePush(
            customerId,
            timestamp,
            $$"""
            {
              "locations": {
                "created": [],
                "updated": [{
                  "id": "{{locationId}}",
                  "name_en": "stale edit"
                }],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("MOBILE_SYNC_PUSH_CONFLICT", CorePushHttp.ErrorCodes(body));
    }

    private async Task PushLocation(Guid customerId, string coreId, string nameEn)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "locations": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "{{nameEn}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushLocationUpdate(Guid customerId, string coreId, string nameEn)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "locations": { "updated": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "name_en": "{{nameEn}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> MobilePull(Guid customerId, long lastPulledAt)
    {
        return await CorePushHttp.PostMobilePullAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{lastPulledAt}}
            }
            """);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> MobilePush(
        Guid customerId,
        long lastPulledAt,
        string changesJson)
    {
        return await CorePushHttp.PostMobilePushAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{lastPulledAt}},
              "changes": {{changesJson}}
            }
            """);
    }

    private static JsonElement Changes(JsonDocument body) => CorePushHttp.Data(body).GetProperty("changes");

    private static string ExpectedCompositeId(Guid customerId, string coreId) => $"{customerId}@{coreId}";

    private static string UniqueCoreId() => Guid.NewGuid().ToString("N")[..12];
}
