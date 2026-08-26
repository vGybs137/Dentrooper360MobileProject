using System.Net;
using System.Text.Json;
using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Common.Helpers;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class MobilePushEngineTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MobilePushEngineTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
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

    [Fact]
    public async Task Push_CreateAppointmentType_ThenPullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        string typeCoreId = UniqueCoreId();
        string typeId = ExpectedCompositeId(customerId, typeCoreId);

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "appointment_types": {
                "created": [{
                  "id": "{{typeId}}",
                  "name_en": "mobile checkup",
                  "color": "#00002A"
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement types = Changes(pullBody).GetProperty("appointment_types");
        Assert.Equal(1, types.GetProperty("created").GetArrayLength());
        Assert.Equal("Mobile checkup", types.GetProperty("created")[0].GetProperty("name_en").GetString());
        Assert.Equal("#00002A", types.GetProperty("created")[0].GetProperty("color").GetString());
    }

    [Fact]
    public async Task Push_CreateExistingAppointmentType_UpdatesWithoutError()
    {
        Guid customerId = Guid.NewGuid();
        string typeCoreId = UniqueCoreId();
        string typeId = ExpectedCompositeId(customerId, typeCoreId);

        await PushAppointmentType(customerId, typeCoreId, "checkup", 10);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (response, _) = await MobilePush(
            customerId,
            timestamp,
            $$"""
            {
              "appointment_types": {
                "created": [{
                  "id": "{{typeId}}",
                  "name_en": "mobile rename",
                  "color": "#000063"
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement types = Changes(secondPull).GetProperty("appointment_types");
        Assert.Equal(1, types.GetProperty("updated").GetArrayLength());
        Assert.Equal("Mobile rename", types.GetProperty("updated")[0].GetProperty("name_en").GetString());
        Assert.Equal("#000063", types.GetProperty("updated")[0].GetProperty("color").GetString());
    }

    [Fact]
    public async Task Push_UpdateMissingAppointmentType_CreatesIt()
    {
        Guid customerId = Guid.NewGuid();
        string typeCoreId = UniqueCoreId();
        string typeId = ExpectedCompositeId(customerId, typeCoreId);

        var (response, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "appointment_types": {
                "created": [],
                "updated": [{
                  "id": "{{typeId}}",
                  "name_en": "new type",
                  "color": "#000007"
                }],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement types = Changes(pullBody).GetProperty("appointment_types");
        Assert.Equal(1, types.GetProperty("created").GetArrayLength());
        Assert.Equal("New type", types.GetProperty("created")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Push_DeleteMissingAppointmentType_Succeeds()
    {
        Guid customerId = Guid.NewGuid();
        string typeId = ExpectedCompositeId(customerId, UniqueCoreId());

        var (response, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "appointment_types": {
                "created": [],
                "updated": [],
                "deleted": ["{{typeId}}"]
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Push_AppointmentTypeWhenServerNewer_Returns409Conflict()
    {
        Guid customerId = Guid.NewGuid();
        string typeCoreId = UniqueCoreId();
        string typeId = ExpectedCompositeId(customerId, typeCoreId);

        await PushAppointmentType(customerId, typeCoreId, "checkup", 10);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushAppointmentTypeUpdate(customerId, typeCoreId, "server edit", 20);

        var (response, body) = await MobilePush(
            customerId,
            timestamp,
            $$"""
            {
              "appointment_types": {
                "created": [],
                "updated": [{
                  "id": "{{typeId}}",
                  "name_en": "stale edit",
                  "color": "#00001E"
                }],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("MOBILE_SYNC_PUSH_CONFLICT", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Push_CreatePatient_ThenPullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string currencyCoreId = UniqueCoreId();

        await PushCurrency(customerId, currencyCoreId);

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "patients": {
                "created": [{
                  "id": "{{patientId}}",
                  "currency": "USD",
                  "first_name": "mobile patient",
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

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement patients = Changes(pullBody).GetProperty("patients");
        Assert.Equal(1, patients.GetProperty("created").GetArrayLength());
        JsonElement record = patients.GetProperty("created")[0];
        Assert.Equal("Mobile patient", record.GetProperty("first_name").GetString());
        Assert.False(record.TryGetProperty("currency_id", out _));
        Assert.Equal("USD", record.GetProperty("currency").GetString());
    }

    [Fact]
    public async Task Push_CreateAppointment_ThenPullReturnsIt()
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
                  "subject": "mobile checkup",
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

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement appointments = Changes(pullBody).GetProperty("appointments");
        Assert.Equal(1, appointments.GetProperty("created").GetArrayLength());
        Assert.Equal("Mobile checkup", appointments.GetProperty("created")[0].GetProperty("subject").GetString());
    }

    [Fact]
    public async Task Push_DeleteAppointment_SetsStatusToDeleted()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);

        var (createResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "appointments": {
                "created": [{
                  "id": "{{appointmentId}}",
                  "provider_id": "{{ExpectedCompositeId(customerId, providerCoreId)}}",
                  "patient_id": "{{patientId}}",
                  "subject": "mobile checkup",
                  "status": "New",
                  "start_time": "2026-08-14T08:00:00Z",
                  "end_time": "2026-08-14T08:30:00Z"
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
              "appointments": {
                "created": [],
                "updated": [],
                "deleted": ["{{appointmentId}}"]
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var appointment = await db.Appointments.AsNoTracking().SingleAsync(item => item.Id == appointmentId);

        Assert.Equal("Deleted", appointment.Status);
        Assert.NotNull(appointment.DeletedAt);
    }

    [Fact]
    public async Task Push_CreateService_ThenPullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string serviceCoreId = UniqueCoreId();
        string serviceId = ExpectedCompositeId(customerId, serviceCoreId);

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushServiceStatus(customerId, statusCoreId, "planned");

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "services": {
                "created": [{
                  "id": "{{serviceId}}",
                  "provider_id": "{{ExpectedCompositeId(customerId, providerCoreId)}}",
                  "patient_id": "{{patientId}}",
                  "status": "Planned",
                  "name_en": "mobile cleaning",
                  "date": "2026-08-14T08:00:00Z",
                  "fee": 120.5
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement services = Changes(pullBody).GetProperty("services");
        Assert.Equal(1, services.GetProperty("created").GetArrayLength());
        Assert.Equal("Mobile cleaning", services.GetProperty("created")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Push_CreatePayment_ThenPullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string typeCoreId = UniqueCoreId();
        string methodCoreId = UniqueCoreId();
        string currencyCoreId = UniqueCoreId();
        string statusCoreId = UniqueCoreId();
        string paymentCoreId = UniqueCoreId();
        string paymentId = ExpectedCompositeId(customerId, paymentCoreId);

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);
        await PushPaymentLookups(customerId, typeCoreId, methodCoreId, currencyCoreId, statusCoreId);

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "payments": {
                "created": [{
                  "id": "{{paymentId}}",
                  "provider_id": "{{ExpectedCompositeId(customerId, providerCoreId)}}",
                  "patient_id": "{{patientId}}",
                  "type": "Cash",
                  "method": "Card",
                  "currency": "USD",
                  "status": "Completed",
                  "amount": 1500,
                  "date": "2026-08-14T08:00:00Z",
                  "is_posted": false,
                  "is_active": true
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement payments = Changes(pullBody).GetProperty("payments");
        Assert.Equal(1, payments.GetProperty("created").GetArrayLength());
        Assert.Equal(1500, payments.GetProperty("created")[0].GetProperty("amount").GetInt32());
    }

    [Fact]
    public async Task Push_CreateRecall_ThenPullReturnsIt()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();
        string recallCoreId = UniqueCoreId();
        string recallId = ExpectedCompositeId(customerId, recallCoreId);

        await PushPerson(customerId, personId);
        await PushProvider(customerId, personId, providerCoreId);
        await PushPatient(customerId, patientId, personId);

        var (pushResponse, _) = await MobilePush(
            customerId,
            0,
            $$"""
            {
              "recalls": {
                "created": [{
                  "id": "{{recallId}}",
                  "provider_id": "{{ExpectedCompositeId(customerId, providerCoreId)}}",
                  "patient_id": "{{patientId}}",
                  "service_name_en": "mobile cleaning",
                  "interval": 6,
                  "reminder_interval": 1,
                  "date": "2026-08-14T08:00:00Z",
                  "due_date": "2027-02-14T08:00:00Z",
                  "is_active": true
                }],
                "updated": [],
                "deleted": []
              }
            }
            """);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);

        var (_, pullBody) = await MobilePull(customerId, 0);
        JsonElement recalls = Changes(pullBody).GetProperty("recalls");
        Assert.Equal(1, recalls.GetProperty("created").GetArrayLength());
        Assert.Equal("Mobile cleaning", recalls.GetProperty("created")[0].GetProperty("service_name_en").GetString());
    }

    private async Task PushPerson(Guid customerId, Guid personId, string? coreId = null, string firstName = "pat")
    {
        coreId ??= UniqueCoreId();
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "created": [{ "mobile_id": "{{personId}}", "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "{{firstName}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPersonUpdate(Guid customerId, Guid personId, string personCoreId, string firstName)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "updated": [{ "mobile_id": "{{personId}}", "core_id": "{{personCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "first_name": "{{firstName}}" }] } }"""));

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

    private async Task PushServiceStatus(Guid customerId, string statusCoreId, string nameEn)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "service_statuses": { "created": [{ "core_id": "{{statusCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "{{nameEn}}" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushCurrency(Guid customerId, string currencyCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "currencies": { "created": [{ "core_id": "{{currencyCoreId}}", "created_at": "2026-01-01T00:00:00Z", "symbol": "USD" }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushPaymentLookups(
        Guid customerId,
        string typeCoreId,
        string methodCoreId,
        string currencyCoreId,
        string statusCoreId)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""
                {
                  "payment_types": { "created": [{ "core_id": "{{typeCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "cash" }] },
                  "payment_methods": { "created": [{ "core_id": "{{methodCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "card" }] },
                  "currencies": { "created": [{ "core_id": "{{currencyCoreId}}", "created_at": "2026-01-01T00:00:00Z", "symbol": "USD" }] },
                  "payment_statuses": { "created": [{ "core_id": "{{statusCoreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "completed" }] }
                }
                """));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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

    private async Task PushAppointmentType(Guid customerId, string coreId, string nameEn, int color)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "appointment_types": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "name_en": "{{nameEn}}", "color": {{color}} }] } }"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task PushAppointmentTypeUpdate(Guid customerId, string coreId, string nameEn, int color)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "appointment_types": { "updated": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "name_en": "{{nameEn}}", "color": {{color}} }] } }"""));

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
