using System.Net;
using System.Text.Json;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class MobilePullPagingTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MobilePullPagingTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Pull_PagedWithoutPhotos_OmitsProfilePhotoAndContinuesPatientsOnly()
    {
        Guid customerId = Guid.NewGuid();
        Guid firstPatientId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
        Guid secondPatientId = Guid.Parse("00000000-0000-0000-0000-0000000000b1");
        Guid firstPersonId = Guid.NewGuid();
        Guid secondPersonId = Guid.NewGuid();
        string locationCoreId = UniqueCoreId();

        await PushLocation(customerId, locationCoreId, "main");
        string firstPersonCoreId = await PushPerson(customerId, firstPersonId);
        await PushPerson(customerId, secondPersonId);
        await PushPatient(customerId, firstPatientId, firstPersonId);
        await PushPatient(customerId, secondPatientId, secondPersonId);
        await PushPersonPhoto(customerId, firstPersonId, firstPersonCoreId, "AQID");

        var (firstResponse, firstBody) = await Pull(customerId, limit: 1, patientAfterId: null);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        JsonElement firstData = CorePushHttp.Data(firstBody);
        Assert.True(firstData.GetProperty("hasMore").GetBoolean());
        Assert.Equal(firstPatientId.ToString(), firstData.GetProperty("nextPatientId").GetString());

        JsonElement firstChanges = firstData.GetProperty("changes");
        Assert.True(firstChanges.TryGetProperty("locations", out JsonElement locations));
        Assert.Equal(1, locations.GetProperty("created").GetArrayLength());

        JsonElement firstPatient = PatientRecord(firstChanges, firstPatientId);
        Assert.False(firstPatient.TryGetProperty("profile_photo", out _));

        var (secondResponse, secondBody) = await Pull(customerId, limit: 1, patientAfterId: firstPatientId);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        JsonElement secondChanges = CorePushHttp.Data(secondBody).GetProperty("changes");
        Assert.False(secondChanges.TryGetProperty("locations", out _));
        JsonElement secondPatient = PatientRecord(secondChanges, secondPatientId);
        Assert.False(secondPatient.TryGetProperty("profile_photo", out _));
    }

    private static JsonElement PatientRecord(JsonElement changes, Guid patientId)
    {
        JsonElement patients = changes.GetProperty("patients").GetProperty("created");
        foreach (JsonElement record in patients.EnumerateArray())
        {
            if (record.GetProperty("id").GetString() == patientId.ToString())
                return record;
        }

        throw new Xunit.Sdk.XunitException($"Patient {patientId} was not in the page.");
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> Pull(
        Guid customerId,
        int limit,
        Guid? patientAfterId)
    {
        string after = patientAfterId is Guid id
            ? $", \"patient_after_id\": \"{id}\""
            : string.Empty;

        return await CorePushHttp.PostMobilePullAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0,
              "limit": {{limit}},
              "include_profile_photos": false{{after}}
            }
            """);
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

    private async Task<string> PushPerson(Guid customerId, Guid personId)
    {
        string coreId = UniqueCoreId();
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "created": [{ "mobile_id": "{{personId}}", "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "Pat" }] } }"""));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return coreId;
    }

    private async Task PushPersonPhoto(Guid customerId, Guid personId, string personCoreId, string profilePhoto)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "updated": [{ "mobile_id": "{{personId}}", "core_id": "{{personCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "first_name": "Pat", "profile_photo": "{{profilePhoto}}" }] } }"""));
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

    private static string UniqueCoreId() => Guid.NewGuid().ToString("N")[..12];
}
