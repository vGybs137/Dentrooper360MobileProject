using System.Net;
using System.Text.Json;
using Clinic.Infrastructure.Persistence;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class PersonPhotoApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public PersonPhotoApiContractTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Omitted_photo_on_first_sync_preserves_an_existing_photo()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string coreId = personId.ToString("N")[..8];
        string photo = Convert.ToBase64String([1, 2, 3, 4]);

        await PostPerson(customerId, personId, coreId, "ada", photo);
        await PostPerson(customerId, personId, coreId, "Ada");

        var person = await LoadPerson(personId);
        Assert.Equal([1, 2, 3, 4], person.ProfilePhoto);
        Assert.Equal("Ada", person.FirstName);
        Assert.NotNull(person.ProfilePhotoUpdatedAt);
    }

    [Fact]
    public async Task Historical_photo_batch_sets_a_missing_photo_and_a_duplicate_is_a_skip()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string coreId = personId.ToString("N")[..8];
        await PostPerson(customerId, personId, coreId, "ada");

        string photo = Convert.ToBase64String([9, 8, 7]);
        var first = await PostPhotos(customerId, coreId, photo);
        Assert.Equal(HttpStatusCode.OK, first.Response.StatusCode);
        Assert.Equal(1, CorePushHttp.Data(first.Body).GetProperty("appliedCount").GetInt32());

        var duplicate = await PostPhotos(customerId, coreId, Convert.ToBase64String([1]));
        Assert.Equal(HttpStatusCode.OK, duplicate.Response.StatusCode);
        Assert.Equal(0, CorePushHttp.Data(duplicate.Body).GetProperty("appliedCount").GetInt32());
        Assert.Equal(1, CorePushHttp.Data(duplicate.Body).GetProperty("skippedCount").GetInt32());

        var person = await LoadPerson(personId);
        Assert.Equal([9, 8, 7], person.ProfilePhoto);
    }

    [Fact]
    public async Task Explicit_clear_removes_the_photo_and_historical_sync_does_not_restore_it()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string coreId = personId.ToString("N")[..8];
        string photo = Convert.ToBase64String([4, 5, 6]);
        await PostPerson(customerId, personId, coreId, "ada", photo);

        var cleared = await CorePushHttp.PostPushAsync(_client, PushUpdate(customerId, personId, coreId, "ada", specified: true));
        Assert.Equal(HttpStatusCode.OK, cleared.Response.StatusCode);

        var person = await LoadPerson(personId);
        Assert.Null(person.ProfilePhoto);
        Assert.NotNull(person.ProfilePhotoUpdatedAt);

        var historical = await PostPhotos(customerId, coreId, photo);
        Assert.Equal(1, CorePushHttp.Data(historical.Body).GetProperty("skippedCount").GetInt32());
        person = await LoadPerson(personId);
        Assert.Null(person.ProfilePhoto);
    }

    [Fact]
    public async Task Photo_batch_does_not_update_another_clinic()
    {
        Guid owner = Guid.NewGuid();
        Guid other = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string coreId = personId.ToString("N")[..8];
        await PostPerson(owner, personId, coreId, "ada");

        var response = await PostPhotos(other, coreId, Convert.ToBase64String([1, 1, 1]));

        Assert.Equal(HttpStatusCode.OK, response.Response.StatusCode);
        Assert.Contains("PERSON_PHOTO_NOT_FOUND", CorePushHttp.ErrorCodes(response.Body));
        var person = await LoadPerson(personId);
        Assert.Null(person.ProfilePhoto);
        Assert.Equal(owner, person.CustomerId);
    }

    [Fact]
    public async Task Demographic_fields_stay_unchanged_when_a_photo_is_applied()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string coreId = personId.ToString("N")[..8];
        await PostPerson(customerId, personId, coreId, "ada");

        await PostPhotos(customerId, coreId, Convert.ToBase64String([2, 2]));

        var person = await LoadPerson(personId);
        Assert.Equal("Ada", person.FirstName);
        Assert.Equal([2, 2], person.ProfilePhoto);
    }

    private async Task PostPerson(Guid customerId, Guid personId, string coreId, string firstName, string? photo = null)
    {
        string photoJson = photo is null ? "" : $""" , "profile_photo": "{photo}" """;
        var json = CorePushHttp.FirstSyncRequest(customerId, Guid.NewGuid(), $$"""
            {
              "persons": [
                {
                  "mobile_id": "{{personId}}",
                  "core_id": "{{coreId}}",
                  "created_at": "2026-01-01T00:00:00Z",
                  "first_name": "{{firstName}}"{{photoJson}}
                }
              ]
            }
            """);
        var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(CorePushHttp.ErrorCodes(body));
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPhotos(
        Guid customerId,
        string coreId,
        string photo)
    {
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{Guid.NewGuid()}}",
              "photos": [{ "core_id": "{{coreId}}", "profile_photo": "{{photo}}" }]
            }
            """;
        return await CorePushHttp.PostPersonPhotosAsync(_client, json);
    }

    private static string PushUpdate(Guid customerId, Guid personId, string coreId, string firstName, bool specified) =>
        $$"""
        {
          "customer_id": "{{customerId}}",
          "batch_id": "{{Guid.NewGuid()}}",
          "changes": {
            "persons": {
              "updated": [{
                "mobile_id": "{{personId}}",
                "core_id": "{{coreId}}",
                "created_at": "2026-01-01T00:00:00Z",
                "updated_at": "2026-01-03T00:00:00Z",
                "first_name": "{{firstName}}",
                "profile_photo_specified": {{(specified ? "true" : "false")}}
              }]
            }
          }
        }
        """;

    private async Task<Clinic.Infrastructure.Persistence.Models.Person> LoadPerson(Guid personId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        return await db.Persons.AsNoTracking().SingleAsync(person => person.Id == personId);
    }
}
