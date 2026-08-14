using System.Net;
using System.Text.Json;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class CorePullAckApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CorePullAckApiContractTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Pull_MissingCustomerId_Returns422()
    {
        var (response, body) = await CorePushHttp.PostPullAsync(_client, """{ "tables": ["persons"] }""");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PULL_CUSTOMER_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Pull_InvalidTable_Returns422()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "tables": ["titles"]
            }
            """;

        var (response, body) = await CorePushHttp.PostPullAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PULL_TABLE_INVALID", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Pull_EmptyOutbox_ReturnsEmptyChanges()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}"
            }
            """;

        var (response, body) = await CorePushHttp.PostPullAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());
        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal(0, data.GetProperty("createdCount").GetInt32());
        Assert.Equal(JsonValueKind.Object, data.GetProperty("changes").ValueKind);
    }

    [Fact]
    public async Task Ack_MissingBatchId_Returns422()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "created": []
            }
            """;

        var (response, body) = await CorePushHttp.PostAckAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("ACK_BATCH_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Ack_UnknownBatch_Returns422()
    {
        var json = $$"""
            {
              "customer_id": "{{Guid.NewGuid()}}",
              "batch_id": "{{Guid.NewGuid()}}"
            }
            """;

        var (response, body) = await CorePushHttp.PostAckAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("ACK_BATCH_NOT_FOUND", CorePushHttp.ErrorCodes(body));
    }
}
