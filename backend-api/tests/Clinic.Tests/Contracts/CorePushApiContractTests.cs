using System.Net;
using System.Text;
using System.Text.Json;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class CorePushApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CorePushApiContractTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Get_Sync_RequiresAuthentication()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/sync");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Push_MissingCustomerId_Returns401()
    {
        var json = """
            {
              "batch_id": "11111111-1111-1111-1111-111111111111",
              "changes": { "titles": { "created": [] } }
            }
            """;

        var (response, _) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Push_EmptyGuidCustomerId_Returns401()
    {
        var json = CorePushHttp.PushRequest(
            Guid.Empty,
            Guid.NewGuid(),
            """{ "titles": { "created": [{ "core_id": "1", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "Dr" }] } }""");

        var (response, _) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Push_MissingBatchId_Returns422()
    {
        var json = """
            {
              "customer_id": "11111111-1111-1111-1111-111111111111",
              "changes": { "titles": { "created": [] } }
            }
            """;

        var (response, body) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PUSH_BATCH_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Push_NullChanges_Returns422()
    {
        var json = """
            {
              "customer_id": "11111111-1111-1111-1111-111111111111",
              "batch_id": "22222222-2222-2222-2222-222222222222"
            }
            """;

        var (response, body) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PUSH_CHANGES_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Push_EmptyChanges_Returns422()
    {
        var json = CorePushHttp.PushRequest(Guid.NewGuid(), Guid.NewGuid(), "{}");

        var (response, body) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PUSH_CHANGES_EMPTY", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Push_InvalidJson_WithoutAuthentication_Returns401()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await _client.PostAsync("/api/sync/core/push", content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Push_InvalidJson_WithAuthentication_Returns400()
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            "{ not json",
            bearerToken: CorePushHttp.IssueCoreToken(_factory, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Push_EmptyBody_WithoutAuthentication_Returns401()
    {
        using var content = new StringContent("", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await _client.PostAsync("/api/sync/core/push", content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Push_EmptyBody_WithAuthentication_Returns400()
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            "",
            bearerToken: CorePushHttp.IssueCoreToken(_factory, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Push_SuccessfulCreate_Returns200WithCamelCasePayload()
    {
        Guid customerId = Guid.NewGuid();
        Guid batchId = Guid.NewGuid();
        string coreId = Guid.NewGuid().ToString("N")[..8];

        var json = CorePushHttp.PushRequest(customerId, batchId, $$"""
            {
              "titles": {
                "created": [
                  { "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "doctor", "name_ar": "طبيب" }
                ]
              }
            }
            """);

        var (response, body) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());
        Assert.True(body.RootElement.GetProperty("errors").ValueKind is JsonValueKind.Null or JsonValueKind.Undefined);

        var data = CorePushHttp.Data(body);
        Assert.Equal(customerId, data.GetProperty("customerId").GetGuid());
        Assert.Equal(batchId, data.GetProperty("batchId").GetGuid());
        Assert.Equal(1, data.GetProperty("createdCount").GetInt32());
        Assert.Equal(0, data.GetProperty("updatedCount").GetInt32());
        Assert.Equal(0, data.GetProperty("deletedCount").GetInt32());
        Assert.Equal(JsonValueKind.Array, data.GetProperty("errors").ValueKind);
        Assert.Equal(0, data.GetProperty("errors").GetArrayLength());
        Assert.Equal(JsonValueKind.Array, data.GetProperty("warnings").ValueKind);
        Assert.NotEqual(default, data.GetProperty("syncTimestamp").GetDateTimeOffset());
    }

    [Fact]
    public async Task Push_RowValidationFailure_StillReturns200WithDataErrors()
    {
        var json = CorePushHttp.PushRequest(Guid.NewGuid(), Guid.NewGuid(), """
            {
              "titles": {
                "created": [
                  { "core_id": "1", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }
                ]
              }
            }
            """);

        var (response, body) = await CorePushHttp.PostPushAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(0, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
        Assert.Contains("CORE_PUSH_TITLE_NAME_EN_REQUIRED", CorePushHttp.ErrorCodes(body));
    }
}
