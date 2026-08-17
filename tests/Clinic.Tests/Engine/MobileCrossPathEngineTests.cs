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
                item.EntityId == patientId &&
                item.Operation == SyncEntityOperation.Created);
            Assert.Contains(db.MobileSyncOutbox, item =>
                item.EntityType == SyncEntityType.Person &&
                item.EntityId == patient.PersonId &&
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
                item.EntityId == appointmentId);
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
    public async Task MobilePush_CreateLocation_DoesNotEnqueueOutbox()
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
        Assert.Empty(db.MobileSyncOutbox.Where(item => item.CustomerId == customerId));
    }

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
                $$"""{ "providers": { "created": [{ "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "person_id": "{{personId}}", "username": "docone", "password": "secret", "working_hours_start": "08:00:00", "working_hours_end": "17:00:00" }] } }"""));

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
