using System.Net;
using System.Text;
using System.Text.Json;
using Clinic.Sync.Common;
using Clinic.Sync.Core.FirstSync.Validation;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class CoreFirstSyncApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CoreFirstSyncApiContractTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task FirstSync_MissingCustomerId_Returns401()
    {
        var json = """
            {
              "batch_id": "11111111-1111-1111-1111-111111111111",
              "changes": { "titles": [] }
            }
            """;

        var (response, _) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task FirstSync_MissingBatchId_Returns422()
    {
        var json = """
            {
              "customer_id": "11111111-1111-1111-1111-111111111111",
              "changes": { "titles": [{ "core_id": "1", "name_en": "Dr" }] }
            }
            """;

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("FIRST_SYNC_BATCH_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task FirstSync_NullChanges_Returns422()
    {
        var json = """
            {
              "customer_id": "11111111-1111-1111-1111-111111111111",
              "batch_id": "22222222-2222-2222-2222-222222222222"
            }
            """;

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("FIRST_SYNC_CHANGES_REQUIRED", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task FirstSync_EmptyChanges_Returns422()
    {
        var json = CorePushHttp.FirstSyncRequest(Guid.NewGuid(), Guid.NewGuid(), "{}");

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("FIRST_SYNC_CHANGES_EMPTY", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task FirstSync_EmptyTableArrays_Returns422()
    {
        var json = CorePushHttp.FirstSyncRequest(Guid.NewGuid(), Guid.NewGuid(), """{ "titles": [] }""");

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("FIRST_SYNC_CHANGES_EMPTY", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task FirstSync_OverRowBudget_Returns422()
    {
        string records = string.Join(
            ",",
            Enumerable.Range(0, CoreFirstSyncRequestPayloadValidator.MaxRecordCount + 1)
                .Select(index => $$"""{"core_id":"{{index}}","created_at":"2026-01-01T00:00:00Z","name_en":"n"}"""));
        var json = CorePushHttp.FirstSyncRequest(Guid.NewGuid(), Guid.NewGuid(), $$"""{ "titles": [{{records}}] }""");

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("FIRST_SYNC_CHANGES_TOO_LARGE", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task FirstSync_PersonAndPatientInOneRequest_CommitsBoth()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        var json = CorePushHttp.FirstSyncRequest(customerId, Guid.NewGuid(), $$"""
            {
              "persons": [
                {
                  "mobile_id": "{{personId}}",
                  "core_id": "{{personId.ToString("N")[..8]}}",
                  "created_at": "2026-01-01T00:00:00Z",
                  "first_name": "pat"
                }
              ],
              "patients": [
                {
                  "mobile_id": "{{patientId}}",
                  "core_id": "{{patientId.ToString("N")[..8]}}",
                  "created_at": "2026-01-01T00:00:00Z",
                  "person_id": "{{personId}}"
                }
              ]
            }
            """);

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(CorePushHttp.ErrorCodes(body));
        var data = CorePushHttp.Data(body);
        Assert.Equal(2, data.GetProperty("createdCount").GetInt32());
    }

    [Fact]
    public async Task FirstSync_InvalidJson_WithoutAuthentication_Returns401()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await _client.PostAsync("/api/sync/core/first-sync", content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task FirstSync_SuccessfulCreate_Returns200WithFlatPayloadSemantics()
    {
        Guid customerId = Guid.NewGuid();
        Guid batchId = Guid.NewGuid();
        string coreId = Guid.NewGuid().ToString("N")[..8];

        var json = CorePushHttp.FirstSyncRequest(customerId, batchId, $$"""
            {
              "titles": [
                { "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "name_en": "doctor", "name_ar": "طبيب" }
              ]
            }
            """);

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        var data = CorePushHttp.Data(body);
        Assert.Equal(customerId, data.GetProperty("customerId").GetGuid());
        Assert.Equal(batchId, data.GetProperty("batchId").GetGuid());
        Assert.Equal(1, data.GetProperty("createdCount").GetInt32());
        Assert.Equal(0, data.GetProperty("updatedCount").GetInt32());
        Assert.False(data.TryGetProperty("deletedCount", out _));
        Assert.Equal(JsonValueKind.Array, data.GetProperty("errors").ValueKind);
        Assert.Equal(0, data.GetProperty("errors").GetArrayLength());
        Assert.NotEqual(default, data.GetProperty("syncTimestamp").GetDateTimeOffset());
    }

    [Fact]
    public async Task FirstSync_RepeatedBatchId_ReturnsTheAcceptedResultWithoutApplyingAgain()
    {
        Guid customerId = Guid.NewGuid();
        Guid batchId = Guid.NewGuid();
        string coreId = Guid.NewGuid().ToString("N")[..8];
        var json = CorePushHttp.FirstSyncRequest(customerId, batchId, $$"""
            {
              "titles": [
                { "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "Doctor" }
              ]
            }
            """);

        var (first, firstBody) = await CorePushHttp.PostFirstSyncAsync(_client, json);
        var (second, secondBody) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(1, CorePushHttp.Data(firstBody).GetProperty("createdCount").GetInt32());
        Assert.Equal(1, CorePushHttp.Data(secondBody).GetProperty("createdCount").GetInt32());
        Assert.Equal(0, CorePushHttp.Data(secondBody).GetProperty("updatedCount").GetInt32());
    }

    [Fact]
    public async Task FirstSync_ExistingRow_OverridesAndCountsAsUpdated()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = Guid.NewGuid().ToString("N")[..8];

        var first = CorePushHttp.FirstSyncRequest(customerId, Guid.NewGuid(), $$"""
            {
              "titles": [
                { "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "Doctor" }
              ]
            }
            """);

        var (firstResponse, _) = await CorePushHttp.PostFirstSyncAsync(_client, first);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var second = CorePushHttp.FirstSyncRequest(customerId, Guid.NewGuid(), $$"""
            {
              "titles": [
                { "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "name_en": "Professor" }
              ]
            }
            """);

        var (secondResponse, body) = await CorePushHttp.PostFirstSyncAsync(_client, second);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var data = CorePushHttp.Data(body);
        Assert.Equal(0, data.GetProperty("createdCount").GetInt32());
        Assert.Equal(1, data.GetProperty("updatedCount").GetInt32());
    }

    [Fact]
    public async Task FirstSync_PushStyleCreatedWrapper_IsRejected()
    {
        var json = CorePushHttp.FirstSyncRequest(Guid.NewGuid(), Guid.NewGuid(), """
            {
              "titles": {
                "created": [
                  { "core_id": "1", "created_at": "2026-01-01T00:00:00Z", "name_en": "Doctor" }
                ]
              }
            }
            """);

        var (response, _) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FirstSync_MissingPersonFk_ReturnsSoftError()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string providerCoreId = Guid.NewGuid().ToString("N")[..8];

        var json = CorePushHttp.FirstSyncRequest(customerId, Guid.NewGuid(), $$"""
            {
              "providers": [
                {
                  "core_id": "{{providerCoreId}}",
                  "created_at": "2026-01-01T00:00:00Z",
                  "updated_at": "2026-01-01T01:00:00Z",
                  "person_id": "{{personId}}",
                  "username": "docone",
                  "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                  "role_id": "provider"
                }
              ]
            }
            """);

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("CORE_PUSH_PROVIDER_PERSON_NOT_FOUND", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task FirstSync_OversizedPersonPhoto_RejectsTheBatch()
    {
        Guid customerId = Guid.NewGuid();
        string photo = new string('A', ProfilePhotoLimit.MaxEncodedCharacters + 4);
        var json = CorePushHttp.FirstSyncRequest(customerId, Guid.NewGuid(), $$"""
            {
              "persons": [
                {
                  "mobile_id": "{{Guid.NewGuid()}}",
                  "core_id": "1",
                  "created_at": "2026-01-01T00:00:00Z",
                  "first_name": "Ada",
                  "profile_photo": "{{photo}}"
                }
              ]
            }
            """);

        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("CORE_PUSH_PERSON_PROFILE_PHOTO_INVALID", CorePushHttp.ErrorCodes(body));
    }
}
