using System.Net;
using System.Text.Json;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobileSyncApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MobileSyncApiContractTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Pull_MissingCustomerId_Returns422WithApiResponseShape()
    {
        var (response, body) = await CorePushHttp.PostMobilePullAsync(_client, """{ "last_pulled_at": 0 }""");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.False(body.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(JsonValueKind.Null, body.RootElement.GetProperty("data").ValueKind);
        Assert.Contains("PULL_CUSTOMER_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsEmptyChangesAndTimestamp()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "last_pulled_at": 0
            }
            """;

        var (response, body) = await CorePushHttp.PostMobilePullAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal(JsonValueKind.Object, data.GetProperty("changes").ValueKind);
        Assert.Empty(data.GetProperty("changes").EnumerateObject());
        Assert.True(data.GetProperty("timestamp").GetInt64() > 0);
        Assert.Equal("full_clinic", data.GetProperty("appliedSyncScope").GetString());
        Assert.Equal(1, data.GetProperty("scopeVersion").GetInt32());
        Assert.False(data.TryGetProperty("customerId", out _));
        Assert.False(data.TryGetProperty("createdCount", out _));
    }

    [Fact]
    public async Task Pull_NegativeLastPulledAt_Returns422()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "last_pulled_at": -1
            }
            """;

        var (response, body) = await CorePushHttp.PostMobilePullAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PULL_LAST_PULLED_AT_INVALID", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Push_MissingChanges_Returns422()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "last_pulled_at": 0
            }
            """;

        var (response, body) = await CorePushHttp.PostMobilePushAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PUSH_CHANGES_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Push_UnsupportedTable_Returns422()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "last_pulled_at": 0,
              "changes": { "titles": { "created": [], "updated": [], "deleted": [] } }
            }
            """;

        var (response, body) = await CorePushHttp.PostMobilePushAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PUSH_TABLE_INVALID", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Push_EmptyChanges_ReturnsApiResponseSuccessWithNullData()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "last_pulled_at": 0,
              "changes": {}
            }
            """;

        var (response, body) = await CorePushHttp.PostMobilePushAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(JsonValueKind.Null, body.RootElement.GetProperty("data").ValueKind);
    }
}
