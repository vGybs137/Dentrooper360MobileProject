using System.Net;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class MobileCrossPathEngineTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MobileCrossPathEngineTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task MobilePush_CreatePatient_EnqueuesOutboxAndCorePullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "patients": {
                "created": [{
                  "id": "{{patientId}}",
                  "first_name": "mobile bridge",
                  "is_active": true,
                  "is_vip": false,
                  "balance": 0
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Patient patient = db.Patients.Single(item => item.Id == patientId);

            Assert.Equal(2, db.MobileSyncOutbox.Count(item =>
                item.CustomerId == customerId &&
                item.Status == SyncOperationStatus.Pending));
            Assert.Contains(db.MobileSyncOutbox, item =>
                item.EntityType == SyncEntityType.Patient &&
                item.EntityId == patientId.ToString() &&
                item.Operation == SyncEntityOperation.Created);
            Assert.Contains(db.MobileSyncOutbox, item =>
                item.EntityType == SyncEntityType.Person &&
                item.EntityId == patient.PersonId.ToString() &&
                item.Operation == SyncEntityOperation.Created);
        }

        var (pullResponse, pullBody) = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{customerId}}", "tables": ["persons", "patients"] }""");

        Assert.Equal(HttpStatusCode.OK, pullResponse.StatusCode);
        JsonElement changes = CorePushHttp.Data(pullBody).GetProperty("changes");
        Assert.Equal(1, changes.GetProperty("persons").GetProperty("created").GetArrayLength());
        Assert.Equal(1, changes.GetProperty("patients").GetProperty("created").GetArrayLength());
        Assert.Equal("Mobile bridge", changes.GetProperty("persons").GetProperty("created")[0].GetProperty("first_name").GetString());
        Assert.Equal(patientId.ToString(), changes.GetProperty("patients").GetProperty("created")[0].GetProperty("mobile_id").GetString());
    }

    [Fact]
    public async Task MobilePush_CreateAppointment_EnqueuesOutboxAndCorePullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "appointments": {
                "created": [{
                  "id": "{{appointmentId}}",
                  "provider_id": "{{ExpectedCompositeId(customerId, providerCoreId)}}",
                  "patient_id": "{{patientId}}",
                  "subject": "mobile bridge",
                  "status": "New",
                  "start_time": "2026-08-14T08:00:00Z",
                  "end_time": "2026-08-14T08:30:00Z"
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            MobileSyncOutbox outbox = db.MobileSyncOutbox.Single(item =>
                item.CustomerId == customerId &&
                item.EntityType == SyncEntityType.Appointment &&
                item.EntityId == appointmentId.ToString());
            Assert.Equal(SyncOperationStatus.Pending, outbox.Status);
            Assert.Equal(SyncEntityOperation.Created, outbox.Operation);
        }

        var (pullResponse, pullBody) = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{customerId}}", "tables": ["appointments"] }""");

        Assert.Equal(HttpStatusCode.OK, pullResponse.StatusCode);
        JsonElement appointments = CorePushHttp.Data(pullBody).GetProperty("changes").GetProperty("appointments");
        Assert.Equal(1, appointments.GetProperty("created").GetArrayLength());
        Assert.Equal("Mobile bridge", appointments.GetProperty("created")[0].GetProperty("subject").GetString());
    }

    [Fact]
    public async Task MobilePush_CreateLocation_EnqueuesOutbox()
    {
        Guid customerId = Guid.NewGuid();
        string locationId = ExpectedCompositeId(customerId, UniqueCoreId());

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

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        MobileSyncOutbox outbox = Assert.Single(db.MobileSyncOutbox.Where(item => item.CustomerId == customerId));
        Assert.Equal(SyncEntityType.Location, outbox.EntityType);
        Assert.Equal(locationId, outbox.EntityId);
        Assert.Equal(SyncEntityOperation.Created, outbox.Operation);
        Assert.Equal(SyncOperationStatus.Pending, outbox.Status);
    }

    [Fact]
    public async Task CorePush_Location_MobilePullFirstSync_ReturnsCreated()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushLocation(customerId, coreId, "main");

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement locations = Changes(body).GetProperty("locations");

        Assert.Equal(1, locations.GetProperty("created").GetArrayLength());
        Assert.Equal(ExpectedCompositeId(customerId, coreId), locations.GetProperty("created")[0].GetProperty("id").GetString());
        Assert.Equal("Main", locations.GetProperty("created")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task CorePush_UpdateLocation_MobilePullIncremental_ReturnsUpdatedOnly()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushLocationUpdate(customerId, coreId, "branch");

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement locations = Changes(secondPull).GetProperty("locations");

        Assert.Empty(locations.GetProperty("created").EnumerateArray());
        Assert.Equal(1, locations.GetProperty("updated").GetArrayLength());
        Assert.Equal("Branch", locations.GetProperty("updated")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task CorePush_DeleteLocation_MobilePullIncremental_ReturnsDeletedIdOnly()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();
        string locationId = ExpectedCompositeId(customerId, coreId);

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushLocationDelete(customerId, coreId);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement locations = Changes(secondPull).GetProperty("locations");

        Assert.Empty(locations.GetProperty("created").EnumerateArray());
        Assert.Empty(locations.GetProperty("updated").EnumerateArray());
        Assert.Equal(1, locations.GetProperty("deleted").GetArrayLength());
        Assert.Equal(locationId, locations.GetProperty("deleted")[0].GetString());
    }

    [Fact]
    public async Task RoundTrip_CorePushLocation_MobilePullThenMobilePushUpdate()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();
        string locationId = ExpectedCompositeId(customerId, coreId);

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (pushResponse, _) = await MobilePush(
            customerId,
            timestamp,
            $$"""
            {
              "locations": {
                "created": [],
                "updated": [{
                  "id": "{{locationId}}",
                  "name_en": "mobile rename"
                }],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement locations = Changes(secondPull).GetProperty("locations");
        Assert.Equal(1, locations.GetProperty("updated").GetArrayLength());
        Assert.Equal("Mobile rename", locations.GetProperty("updated")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task RoundTrip_MobilePushPatient_CorePullAckCompletesOutbox()
    {
        Guid customerId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "patients": {
                "created": [{
                  "id": "{{patientId}}",
                  "first_name": "round trip",
                  "is_active": true,
                  "is_vip": false,
                  "balance": 0
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        var (pullResponse, pullBody) = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{customerId}}", "tables": ["persons", "patients"] }""");

        Assert.Equal(HttpStatusCode.OK, pullResponse.StatusCode);
        Guid batchId = CorePushHttp.Data(pullBody).GetProperty("batchId").GetGuid();
        JsonElement persons = CorePushHttp.Data(pullBody).GetProperty("changes").GetProperty("persons");
        JsonElement patients = CorePushHttp.Data(pullBody).GetProperty("changes").GetProperty("patients");
        string personMobileId = persons.GetProperty("created")[0].GetProperty("mobile_id").GetString()!;
        string personOperationId = CorePushHttp.PullOperationId(pullBody, "persons", personMobileId);
        string patientOperationId = CorePushHttp.PullOperationId(pullBody, "patients", patientId.ToString());

        var (ackResponse, ackBody) = await CorePushHttp.PostAckAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personMobileId}}", "core_id": "core-person-rt" },
                { "operation_id": "{{patientOperationId}}", "table": "patients", "mobile_id": "{{patientId}}", "core_id": "core-patient-rt" }
              ]
            }
            """);

        Assert.Equal(HttpStatusCode.OK, ackResponse.StatusCode);
        Assert.Equal(2, CorePushHttp.Data(ackBody).GetProperty("createdCount").GetInt32());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Assert.All(
                db.MobileSyncOutbox.Where(item => item.CustomerId == customerId),
                item => Assert.Equal(SyncOperationStatus.Completed, item.Status));
        }

        var (secondPullResponse, secondPullBody) = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{customerId}}", "tables": ["persons", "patients"] }""");

        Assert.Equal(HttpStatusCode.OK, secondPullResponse.StatusCode);
        Assert.Equal(0, CorePushHttp.Data(secondPullBody).GetProperty("createdCount").GetInt32());
    }

    [Fact]
    public async Task MobilePush_DeletePatient_CorePullReturnsDeleted()
    {
        Guid customerId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        var (createResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "patients": {
                "created": [{
                  "id": "{{patientId}}",
                  "first_name": "to delete",
                  "is_active": true,
                  "is_vip": false,
                  "balance": 0
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (deleteResponse, _) = await MobilePush(
            customerId,
            timestamp,
            $$"""
            {
              "patients": {
                "created": [],
                "updated": [],
                "deleted": ["{{patientId}}"]
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        var (pullResponse, pullBody) = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{customerId}}", "tables": ["persons", "patients"] }""");

        Assert.Equal(HttpStatusCode.OK, pullResponse.StatusCode);
        JsonElement changes = CorePushHttp.Data(pullBody).GetProperty("changes");
        Assert.Equal(1, changes.GetProperty("persons").GetProperty("deleted").GetArrayLength());
        Assert.Equal(1, changes.GetProperty("patients").GetProperty("deleted").GetArrayLength());
    }

    [Fact]
    public async Task Conflict_MobilePushAfterCoreUpdate_Returns409()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();
        string locationId = ExpectedCompositeId(customerId, coreId);

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushLocationUpdate(customerId, coreId, "server edit");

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

    private async Task PushLocationDelete(Guid customerId, string coreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "locations": { "deleted": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "deleted_at": "2026-01-03T00:00:00Z" }] } }"""));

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

    private static JsonElement Changes(JsonDocument body) => CorePushHttp.Data(body).GetProperty("changes");

    private async Task PushPerson(Guid customerId, Guid personId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "created": [{ "mobile_id": "{{personId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "pat" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPatient(Guid customerId, Guid patientId, Guid personId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "patients": { "created": [{ "mobile_id": "{{patientId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "person_id": "{{personId}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushProvider(Guid customerId, Guid personId, string providerCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "providers": { "created": [{ "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "person_id": "{{personId}}", "username": "docone", "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b", "role_id": "provider" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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

    private static string ExpectedCompositeId(Guid customerId, string coreId) => $"{customerId}@{coreId}";

    private static string UniqueCoreId() => Guid.NewGuid().ToString("N")[..12];
}
