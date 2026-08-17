using System.Net;
using System.Text.Json;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class MobilePullEngineTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MobilePullEngineTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedLocation()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushLocation(customerId, coreId, "main");

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement locations = Changes(body).GetProperty("locations");

        Assert.Equal(1, locations.GetProperty("created").GetArrayLength());
        Assert.Empty(locations.GetProperty("updated").EnumerateArray());
        Assert.Empty(locations.GetProperty("deleted").EnumerateArray());

        JsonElement record = locations.GetProperty("created")[0];
        Assert.Equal(ExpectedLocationId(customerId, coreId), record.GetProperty("id").GetString());
        Assert.Equal("Main", record.GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedLocationOnly()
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
        Assert.Empty(locations.GetProperty("deleted").EnumerateArray());
        Assert.Equal("Branch", locations.GetProperty("updated")[0].GetProperty("name_en").GetString());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsDeletedLocationIdOnly()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();
        string locationId = ExpectedLocationId(customerId, coreId);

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
    public async Task Pull_FirstSync_ReturnsCreatedAppointmentType()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushAppointmentType(customerId, coreId, "checkup", 42);

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement types = Changes(body).GetProperty("appointment_types");

        Assert.Equal(1, types.GetProperty("created").GetArrayLength());
        JsonElement record = types.GetProperty("created")[0];
        Assert.Equal(ExpectedCompositeId(customerId, coreId), record.GetProperty("id").GetString());
        Assert.Equal("Checkup", record.GetProperty("name_en").GetString());
        Assert.Equal(42, record.GetProperty("color").GetInt32());
    }

    [Fact]
    public async Task Pull_FirstSync_ReturnsCreatedPatient()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        await PushPerson(customerId, personId);
        await PushPatient(customerId, patientId, personId);

        var (_, body) = await MobilePull(customerId, 0);
        JsonElement patients = Changes(body).GetProperty("patients");

        Assert.Equal(1, patients.GetProperty("created").GetArrayLength());
        JsonElement record = patients.GetProperty("created")[0];
        Assert.Equal(patientId, record.GetProperty("id").GetGuid());
        Assert.False(record.TryGetProperty("person_id", out _));
        Assert.Equal("Pat", record.GetProperty("first_name").GetString());
        Assert.True(record.GetProperty("is_active").GetBoolean());
        Assert.False(record.GetProperty("is_vip").GetBoolean());
        Assert.Equal(0, record.GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task Pull_Incremental_ReturnsUpdatedPatientWhenPersonChanges()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string personCoreId = UniqueCoreId();

        await PushPerson(customerId, personId, personCoreId, "Jane");
        await PushPatient(customerId, patientId, personId);

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        await PushPersonUpdate(customerId, personId, personCoreId, "Janet");

        var (_, secondPull) = await MobilePull(customerId, timestamp);
        JsonElement patients = Changes(secondPull).GetProperty("patients");

        Assert.Empty(patients.GetProperty("created").EnumerateArray());
        Assert.Equal(1, patients.GetProperty("updated").GetArrayLength());
        Assert.Empty(patients.GetProperty("deleted").EnumerateArray());
        Assert.Equal("Janet", patients.GetProperty("updated")[0].GetProperty("first_name").GetString());
    }

    [Fact]
    public async Task Pull_NoChangesSinceTimestamp_ReturnsEmptyLocations()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await PushLocation(customerId, coreId, "main");

        var (_, firstPull) = await MobilePull(customerId, 0);
        long timestamp = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        var (_, secondPull) = await MobilePull(customerId, timestamp);

        Assert.False(Changes(secondPull).TryGetProperty("locations", out _));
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

    private static string ExpectedCompositeId(Guid customerId, string coreId) => $"{customerId}@{coreId}";

    private static string ExpectedLocationId(Guid customerId, string coreId) => ExpectedCompositeId(customerId, coreId);

    private static string UniqueCoreId() => Guid.NewGuid().ToString("N")[..12];
}
