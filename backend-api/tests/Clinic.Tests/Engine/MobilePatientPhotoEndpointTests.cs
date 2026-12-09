using System.Net;
using System.Text.Json;
using Clinic.Sync.Mobile.Photos;
using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class MobilePatientPhotoEndpointTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly HttpClient _client;

    public MobilePatientPhotoEndpointTests(CorePushWebApplicationFactory factory)
    {
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task PatientPhotos_PagesInWatermarkOrderAndSkipsAnOversizedImage()
    {
        Guid customerId = Guid.NewGuid();
        Guid firstPatientId = Guid.Parse("00000000-0000-0000-0000-0000000000c1");
        Guid oversizedPatientId = Guid.Parse("00000000-0000-0000-0000-0000000000c2");
        Guid thirdPatientId = Guid.Parse("00000000-0000-0000-0000-0000000000c3");
        Guid firstPersonId = Guid.NewGuid();
        Guid oversizedPersonId = Guid.NewGuid();
        Guid thirdPersonId = Guid.NewGuid();

        string firstPersonCoreId = await PushPatientWithPerson(customerId, firstPatientId, firstPersonId);
        string oversizedPersonCoreId = await PushPatientWithPerson(customerId, oversizedPatientId, oversizedPersonId);
        string thirdPersonCoreId = await PushPatientWithPerson(customerId, thirdPatientId, thirdPersonId);

        await PushPersonPhoto(customerId, firstPersonId, firstPersonCoreId, "AQID");
        await PushPersonPhoto(
            customerId,
            oversizedPersonId,
            oversizedPersonCoreId,
            new string('A', MobilePatientPhotoPagePlanner.MaxEncodedCharacters + 4));
        await PushPersonPhoto(customerId, thirdPersonId, thirdPersonCoreId, "BAUG");

        var (response, body) = await PostPhotos(customerId, limit: 10, updatedAfter: null, afterPatientId: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        JsonElement data = CorePushHttp.Data(body);
        JsonElement photos = data.GetProperty("photos");
        Assert.Equal(2, photos.GetArrayLength());
        Assert.Equal(firstPatientId.ToString(), photos[0].GetProperty("id").GetString());
        Assert.Equal("AQID", photos[0].GetProperty("profilePhoto").GetString());
        Assert.Equal(thirdPatientId.ToString(), photos[1].GetProperty("id").GetString());
        Assert.Equal("BAUG", photos[1].GetProperty("profilePhoto").GetString());
        Assert.False(data.GetProperty("hasMore").GetBoolean());
        Assert.Equal(thirdPatientId.ToString(), data.GetProperty("nextPatientId").GetString());

        long updatedAfter = data.GetProperty("updatedAfter").GetInt64();
        var (nextResponse, nextBody) = await PostPhotos(
            customerId,
            limit: 10,
            updatedAfter,
            thirdPatientId);
        Assert.Equal(HttpStatusCode.OK, nextResponse.StatusCode);
        JsonElement next = CorePushHttp.Data(nextBody);
        Assert.Equal(0, next.GetProperty("photos").GetArrayLength());
        Assert.False(next.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task PatientPhotos_LimitOneReturnsTheNextPatientOnTheFollowingPage()
    {
        Guid customerId = Guid.NewGuid();
        Guid firstPatientId = Guid.Parse("00000000-0000-0000-0000-0000000000d1");
        Guid secondPatientId = Guid.Parse("00000000-0000-0000-0000-0000000000d2");

        Guid firstPersonId = Guid.NewGuid();
        Guid secondPersonId = Guid.NewGuid();
        string firstPersonCoreId = await PushPatientWithPerson(customerId, firstPatientId, firstPersonId);
        string secondPersonCoreId = await PushPatientWithPerson(customerId, secondPatientId, secondPersonId);
        await PushPersonPhoto(customerId, firstPersonId, firstPersonCoreId, "AQID");
        await PushPersonPhoto(customerId, secondPersonId, secondPersonCoreId, "BAUG");

        var (_, firstBody) = await PostPhotos(customerId, limit: 1, updatedAfter: null, afterPatientId: null);
        JsonElement first = CorePushHttp.Data(firstBody);
        Assert.Equal(1, first.GetProperty("photos").GetArrayLength());
        Assert.Equal(firstPatientId.ToString(), first.GetProperty("photos")[0].GetProperty("id").GetString());
        Assert.True(first.GetProperty("hasMore").GetBoolean());

        var (_, secondBody) = await PostPhotos(
            customerId,
            limit: 1,
            first.GetProperty("updatedAfter").GetInt64(),
            Guid.Parse(first.GetProperty("nextPatientId").GetString()!));
        JsonElement second = CorePushHttp.Data(secondBody);
        Assert.Equal(secondPatientId.ToString(), second.GetProperty("photos")[0].GetProperty("id").GetString());
    }

    private async Task<string> PushPatientWithPerson(Guid customerId, Guid patientId, Guid personId)
    {
        string personCoreId = UniqueCoreId();
        var (personResponse, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "created": [{ "mobile_id": "{{personId}}", "core_id": "{{personCoreId}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "Pat" }] } }"""));
        Assert.Equal(HttpStatusCode.OK, personResponse.StatusCode);

        var (patientResponse, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "patients": { "created": [{ "mobile_id": "{{patientId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "person_id": "{{personId}}" }] } }"""));
        Assert.Equal(HttpStatusCode.OK, patientResponse.StatusCode);
        return personCoreId;
    }

    private async Task PushPersonPhoto(
        Guid customerId,
        Guid personId,
        string personCoreId,
        string profilePhoto)
    {
        var (response, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                $$"""{ "persons": { "updated": [{ "mobile_id": "{{personId}}", "core_id": "{{personCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-02T00:00:00Z", "first_name": "Pat", "profile_photo": "{{profilePhoto}}" }] } }"""));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPhotos(
        Guid customerId,
        int limit,
        long? updatedAfter,
        Guid? afterPatientId)
    {
        string cursor = updatedAfter is long milliseconds && afterPatientId is Guid after
            ? $", \"updated_after\": {milliseconds}, \"after_patient_id\": \"{after}\""
            : string.Empty;

        return await CorePushHttp.PostMobilePatientPhotosAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "limit": {{limit}}{{cursor}}
            }
            """);
    }

    private static string UniqueCoreId() => Guid.NewGuid().ToString("N")[..12];
}
