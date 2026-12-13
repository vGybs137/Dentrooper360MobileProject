using System.Text.Json;
using Clinic.Application.Security.Authentication;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

/// <summary>
/// Runs clinical first sync, photo apply, deletion, and historical retry against a local Mobile test database.
/// </summary>
public sealed class PersonPhotoSqlServerWorkflowTests : IClassFixture<PersonPhotoSqlServerWorkflowTests.SqlServerPhotoFactory>
{
    private const int PersonCount = 50_000;
    private readonly SqlServerPhotoFactory _factory;
    private readonly HttpClient _client;

    public PersonPhotoSqlServerWorkflowTests(SqlServerPhotoFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Clinical_sync_photo_sync_deletion_and_historical_retry_stay_consistent()
    {
        Guid customerId = Guid.NewGuid();
        int created = 0;
        for (int start = 1; start <= PersonCount; start += 1000)
        {
            string records = string.Join(
                ",",
                Enumerable.Range(start, 1000).Select(index =>
                    $$"""{"mobile_id":"{{Guid.NewGuid()}}","core_id":"{{index}}","created_at":"2026-01-01T00:00:00Z","first_name":"p{{index}}"}"""));
            var json = CorePushHttp.FirstSyncRequest(customerId, Guid.NewGuid(), $$"""{ "persons": [{{records}}] }""");
            var (response, body) = await CorePushHttp.PostFirstSyncAsync(_client, json);
            Assert.True(response.IsSuccessStatusCode, body.RootElement.ToString());
            created += CorePushHttp.Data(body).GetProperty("createdCount").GetInt32();
        }

        Assert.Equal(PersonCount, created);

        await using (var db = _factory.CreateDbContext())
        {
            int undecided = await db.Persons.CountAsync(person =>
                person.CustomerId == customerId &&
                person.ProfilePhoto == null &&
                person.ProfilePhotoUpdatedAt == null);
            Assert.Equal(PersonCount, undecided);
        }

        string photo = Convert.ToBase64String([7, 7, 7]);
        var applied = await PostPhotos(customerId, Enumerable.Range(1, 10).Select(index => (index.ToString(), photo)));
        Assert.Equal(10, CorePushHttp.Data(applied.Body).GetProperty("appliedCount").GetInt32());
        Assert.Equal(0, CorePushHttp.Data(applied.Body).GetProperty("errors").GetArrayLength());

        Guid clearedId;
        await using (var db = _factory.CreateDbContext())
        {
            var person = await db.Persons.SingleAsync(item => item.CustomerId == customerId && item.CoreId == "1");
            clearedId = person.Id;
            Assert.Equal([7, 7, 7], person.ProfilePhoto);
        }

        var cleared = await CorePushHttp.PostPushAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{Guid.NewGuid()}}",
              "changes": {
                "persons": {
                  "updated": [{
                    "mobile_id": "{{clearedId}}",
                    "core_id": "1",
                    "created_at": "2026-01-01T00:00:00Z",
                    "updated_at": "2026-01-03T00:00:00Z",
                    "first_name": "p1",
                    "profile_photo_specified": true
                  }]
                }
              }
            }
            """);
        Assert.True(cleared.Response.IsSuccessStatusCode, cleared.Body.RootElement.ToString());

        var retry = await PostPhotos(customerId, [("1", photo)]);
        Assert.Equal(0, CorePushHttp.Data(retry.Body).GetProperty("appliedCount").GetInt32());
        Assert.Equal(1, CorePushHttp.Data(retry.Body).GetProperty("skippedCount").GetInt32());

        await using (var db = _factory.CreateDbContext())
        {
            var person = await db.Persons.SingleAsync(item => item.Id == clearedId);
            Assert.Null(person.ProfilePhoto);
            Assert.NotNull(person.ProfilePhotoUpdatedAt);
        }

        Guid deletedBeforeMigration = Guid.NewGuid();
        await using (var db = _factory.CreateDbContext())
        {
            db.Persons.Add(new Person
            {
                Id = deletedBeforeMigration,
                CustomerId = customerId,
                CoreId = "deleted-before-migration",
                FirstName = "Deleted",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                LastSyncedAt = DateTimeOffset.UtcNow,
                LastModifiedAt = DateTimeOffset.UtcNow,
                ProfilePhoto = null,
                ProfilePhotoUpdatedAt = null,
            });
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync(
                """
                UPDATE [persons]
                SET [profile_photo_updated_at] = COALESCE([last_synced_at], [created_at], SYSDATETIMEOFFSET())
                WHERE [id] = {0} AND [profile_photo_updated_at] IS NULL
                """,
                deletedBeforeMigration);
        }

        var restore = await PostPhotos(customerId, [("deleted-before-migration", photo)]);
        Assert.Equal(0, CorePushHttp.Data(restore.Body).GetProperty("appliedCount").GetInt32());
        Assert.Equal(1, CorePushHttp.Data(restore.Body).GetProperty("skippedCount").GetInt32());
        await using (var db = _factory.CreateDbContext())
        {
            var person = await db.Persons.SingleAsync(item => item.Id == deletedBeforeMigration);
            Assert.Null(person.ProfilePhoto);
        }

        var missing = await PostPhotos(customerId, [("999999", photo), ("2", Convert.ToBase64String([1]))]);
        Assert.Equal(0, CorePushHttp.Data(missing.Body).GetProperty("appliedCount").GetInt32());
        Assert.Contains("PERSON_PHOTO_NOT_FOUND", CorePushHttp.ErrorCodes(missing.Body));
        Assert.Equal(1, CorePushHttp.Data(missing.Body).GetProperty("skippedCount").GetInt32());
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> PostPhotos(
        Guid customerId,
        IEnumerable<(string CoreId, string Photo)> photos)
    {
        string items = string.Join(
            ",",
            photos.Select(photo => $$"""{"core_id":"{{photo.CoreId}}","profile_photo":"{{photo.Photo}}"}"""));
        var json = $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{Guid.NewGuid()}}",
              "photos": [{{items}}]
            }
            """;
        return await CorePushHttp.PostPersonPhotosAsync(_client, json);
    }

    public sealed class SqlServerPhotoFactory : WebApplicationFactory<Program>
    {
        public const string DatabaseName = "Dentrooper360_Mobile_PhotoTest";

        public SqlServerPhotoFactory()
        {
            CreateDatabase();
        }

        public ClinicDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>()
                .UseSqlServer(ConnectionString())
                .Options;
            return new ClinicDbContext(options);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString());
            builder.UseSetting("Jwt:Secret", "test-jwt-secret-at-least-32-characters-long");
            builder.UseSetting("Jwt:Issuer", "Clinic.Api");
            builder.UseSetting("Jwt:Audience", "Clinic.Mobile");
            builder.UseSetting("Jwt:AccessTokenLifetimeMinutes", "10");
            builder.UseSetting("Jwt:CoreAccessTokenLifetimeHours", "6");
            builder.UseSetting("Jwt:RefreshTokenLifetimeDays", "7");
            builder.UseSetting("Crm:BaseUrl", "https://crm.dentrooper.com/");
            builder.UseSetting("Crm:ApiKey", FakeCrmCustomerValidationClient.ApiKey);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = ConnectionString(),
                    ["Jwt:Secret"] = "test-jwt-secret-at-least-32-characters-long",
                    ["Jwt:Issuer"] = "Clinic.Api",
                    ["Jwt:Audience"] = "Clinic.Mobile",
                    ["Jwt:AccessTokenLifetimeMinutes"] = "10",
                    ["Jwt:CoreAccessTokenLifetimeHours"] = "6",
                    ["Jwt:RefreshTokenLifetimeDays"] = "7",
                    ["Crm:BaseUrl"] = "https://crm.dentrooper.com/",
                    ["Crm:ApiKey"] = FakeCrmCustomerValidationClient.ApiKey,
                });
            });
            builder.ConfigureServices(services =>
            {
                Remove(services, descriptor =>
                    descriptor.ServiceType == typeof(ClinicDbContext) ||
                    descriptor.ServiceType == typeof(DbContextOptions) ||
                    descriptor.ServiceType == typeof(DbContextOptions<ClinicDbContext>) ||
                    (descriptor.ServiceType.IsGenericType &&
                     descriptor.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>)) ||
                    descriptor.ServiceType.FullName?.Contains("ClinicDbContext", StringComparison.Ordinal) == true ||
                    descriptor.ImplementationType?.FullName?.Contains("ClinicDbContext", StringComparison.Ordinal) == true);
                services.AddDbContext<ClinicDbContext>(options => options.UseSqlServer(ConnectionString()));

                Remove(services, descriptor => descriptor.ServiceType == typeof(ICrmCustomerValidationClient));
                services.AddSingleton<ICrmCustomerValidationClient, FakeCrmCustomerValidationClient>();
            });
        }

        private static void CreateDatabase()
        {
            using var master = new SqlConnection(
                "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True");
            master.Open();
            using var command = master.CreateCommand();
            command.CommandText = $"""
                IF DB_ID(N'{DatabaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{DatabaseName}];
                END
                CREATE DATABASE [{DatabaseName}];
                """;
            command.ExecuteNonQuery();

            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseSqlServer(ConnectionString()).Options;
            using var db = new ClinicDbContext(options);
            db.Database.Migrate();
        }

        private static string ConnectionString() =>
            $"Server=localhost;Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True";

        private static void Remove(IServiceCollection services, Func<ServiceDescriptor, bool> predicate)
        {
            foreach (var descriptor in services.Where(predicate).ToList())
                services.Remove(descriptor);
        }
    }
}
