using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Performance;

[Trait("Category", "Performance")]
public sealed class MobileSyncPerformanceTests : IClassFixture<CorePushWebApplicationFactory>
{
    private static readonly TimeSpan PullBudget = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan PushBudget = TimeSpan.FromSeconds(15);

    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MobileSyncPerformanceTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
        _client.Timeout = TimeSpan.FromSeconds(30);
    }

    [Fact]
    public async Task Pull_FirstSync_PatientsAndAppointments_CompletesWithinBudget()
    {
        Guid customerId = Guid.NewGuid();
        const int patientCount = 250;
        const int appointmentCount = 250;

        SeedPatientsAndAppointments(customerId, patientCount, appointmentCount);

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostMobilePullAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0
            }
            """);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(stopwatch.Elapsed < PullBudget,
            $"Mobile pull of {patientCount} patients and {appointmentCount} appointments took {stopwatch.Elapsed.TotalSeconds:F2}s (budget {PullBudget.TotalSeconds}s).");

        JsonElement changes = CorePushHttp.Data(body).GetProperty("changes");
        Assert.Equal(patientCount, changes.GetProperty("patients").GetProperty("created").GetArrayLength());
        Assert.Equal(appointmentCount, changes.GetProperty("appointments").GetProperty("created").GetArrayLength());
        Assert.False(changes.TryGetProperty("locations", out _));
        Assert.False(changes.TryGetProperty("services", out _));
        Assert.False(changes.TryGetProperty("payments", out _));
        Assert.False(changes.TryGetProperty("recalls", out _));
    }

    [Fact]
    public async Task Pull_Incremental_PatientsAndAppointments_CompletesWithinBudget()
    {
        Guid customerId = Guid.NewGuid();
        const int patientCount = 180;
        const int appointmentCount = 180;

        SeedPatientsAndAppointments(customerId, patientCount, appointmentCount);

        var (_, firstPull) = await CorePushHttp.PostMobilePullAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0
            }
            """);

        long lastPulledAt = CorePushHttp.Data(firstPull).GetProperty("timestamp").GetInt64();

        UpdatePatientsAndAppointments(customerId, patientCount, appointmentCount);

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostMobilePullAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{lastPulledAt}}
            }
            """);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(stopwatch.Elapsed < PullBudget,
            $"Incremental mobile pull of {patientCount + appointmentCount} updates took {stopwatch.Elapsed.TotalSeconds:F2}s (budget {PullBudget.TotalSeconds}s).");

        JsonElement changes = CorePushHttp.Data(body).GetProperty("changes");
        Assert.Equal(patientCount, changes.GetProperty("patients").GetProperty("updated").GetArrayLength());
        Assert.Equal(appointmentCount, changes.GetProperty("appointments").GetProperty("updated").GetArrayLength());
    }

    [Fact]
    public async Task Push_PatientBatch_CompletesWithinBudget()
    {
        Guid customerId = Guid.NewGuid();
        const int count = 200;

        string changesJson = BuildPatientPushChanges(count);

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostMobilePushAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0,
              "changes": {{changesJson}}
            }
            """);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, CorePushHttp.Data(body).ValueKind);
        Assert.True(stopwatch.Elapsed < PushBudget,
            $"Mobile push of {count} patients took {stopwatch.Elapsed.TotalSeconds:F2}s (budget {PushBudget.TotalSeconds}s).");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(count, db.Patients.Count(item => item.CustomerId == customerId));
    }

    [Fact]
    public async Task Push_AppointmentBatch_CompletesWithinBudget()
    {
        Guid customerId = Guid.NewGuid();
        const int count = 200;

        string providerId = SeedProvider(customerId);
        Guid[] patientIds = SeedPatientRows(customerId, count);
        string changesJson = BuildAppointmentPushChanges(providerId, patientIds);

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostMobilePushAsync(
            _client,
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": 0,
              "changes": {{changesJson}}
            }
            """);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Null, CorePushHttp.Data(body).ValueKind);
        Assert.True(stopwatch.Elapsed < PushBudget,
            $"Mobile push of {count} appointments took {stopwatch.Elapsed.TotalSeconds:F2}s (budget {PushBudget.TotalSeconds}s).");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(count, db.Appointments.Count(item => item.CustomerId == customerId));
    }

    private void SeedPatientsAndAppointments(Guid customerId, int patientCount, int appointmentCount)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        DateTimeOffset baseTime = DateTimeOffset.UtcNow.AddMinutes(-5);
        string providerId = SeedProvider(db, customerId, "perf-provider", baseTime);
        List<Guid> patientIds = new(patientCount);

        for (int index = 0; index < patientCount; index++)
        {
            Guid personId = Guid.NewGuid();
            Guid patientId = Guid.NewGuid();
            patientIds.Add(patientId);
            DateTimeOffset timestamp = baseTime.AddMilliseconds(index + 1);

            db.Persons.Add(new Person
            {
                Id = personId,
                CustomerId = customerId,
                FirstName = $"Patient{index}",
                IsActive = true,
                CreatedAt = timestamp,
                LastSyncedAt = timestamp,
                LastModifiedAt = timestamp
            });

            db.Patients.Add(new Patient
            {
                Id = patientId,
                CustomerId = customerId,
                PersonId = personId,
                CreatedByProviderId = SyncServerScope.ServerId,
                CreatedAt = timestamp,
                LastSyncedAt = timestamp,
                LastModifiedAt = timestamp
            });
        }

        for (int index = 0; index < appointmentCount; index++)
        {
            DateTimeOffset timestamp = baseTime.AddMilliseconds(patientCount + index + 1);

            db.Appointments.Add(new Appointment
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId,
                ProviderId = providerId,
                PatientId = patientIds[index % patientIds.Count],
                Subject = $"Checkup {index}",
                Status = "New",
                StartTime = timestamp,
                EndTime = timestamp.AddMinutes(30),
                CreatedAt = timestamp,
                LastSyncedAt = timestamp,
                LastModifiedAt = timestamp
            });
        }

        db.SaveChanges();
    }

    private void UpdatePatientsAndAppointments(Guid customerId, int patientCount, int appointmentCount)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DateTimeOffset now = DateTimeOffset.UtcNow;

        foreach (Patient patient in db.Patients.Where(item => item.CustomerId == customerId).Take(patientCount))
        {
            patient.Balance += 10;
            patient.UpdatedAt = now;
            patient.LastModifiedAt = now;
        }

        foreach (Appointment appointment in db.Appointments.Where(item => item.CustomerId == customerId).Take(appointmentCount))
        {
            appointment.Subject = $"Updated {appointment.Subject}";
            appointment.UpdatedAt = now;
            appointment.LastModifiedAt = now;
        }

        db.SaveChanges();
    }

    private string SeedProvider(Guid customerId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        return SeedProvider(db, customerId, $"prov-{Guid.NewGuid():N}"[..12], DateTimeOffset.UtcNow.AddMinutes(-5));
    }

    private static string SeedProvider(ClinicDbContext db, Guid customerId, string providerCoreId, DateTimeOffset timestamp)
    {
        Guid personId = Guid.NewGuid();
        string providerId = CoreSyncIdHelper.BuildId(customerId, providerCoreId);

        db.Persons.Add(new Person
        {
            Id = personId,
            CustomerId = customerId,
            FirstName = "Provider",
            IsActive = true,
            CreatedAt = timestamp,
            LastSyncedAt = timestamp,
            LastModifiedAt = timestamp
        });

        db.Providers.Add(new Provider
        {
            Id = providerId,
            CustomerId = customerId,
            CoreId = providerCoreId,
            PersonId = personId,
            Username = $"doc-{providerCoreId}",
            Password = "secret",
            WorkingHoursStart = new TimeOnly(8, 0),
            WorkingHoursEnd = new TimeOnly(17, 0),
            CreatedAt = timestamp,
            LastSyncedAt = timestamp,
            LastModifiedAt = timestamp
        });

        db.SaveChanges();
        return providerId;
    }

    private Guid[] SeedPatientRows(Guid customerId, int count)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DateTimeOffset timestamp = DateTimeOffset.UtcNow.AddMinutes(-5);
        Guid[] ids = new Guid[count];

        for (int index = 0; index < count; index++)
        {
            Guid personId = Guid.NewGuid();
            Guid patientId = Guid.NewGuid();
            ids[index] = patientId;

            db.Persons.Add(new Person
            {
                Id = personId,
                CustomerId = customerId,
                FirstName = $"Seed{index}",
                IsActive = true,
                CreatedAt = timestamp,
                LastSyncedAt = timestamp,
                LastModifiedAt = timestamp
            });

            db.Patients.Add(new Patient
            {
                Id = patientId,
                CustomerId = customerId,
                PersonId = personId,
                CreatedByProviderId = SyncServerScope.ServerId,
                CreatedAt = timestamp,
                LastSyncedAt = timestamp,
                LastModifiedAt = timestamp
            });
        }

        db.SaveChanges();
        return ids;
    }

    private static string BuildPatientPushChanges(int count)
    {
        StringBuilder rows = new();
        rows.Append('[');

        for (int index = 0; index < count; index++)
        {
            if (index > 0)
                rows.Append(',');

            rows.Append($$"""
                {"id":"{{Guid.NewGuid()}}","first_name":"Perf {{index}}","is_active":true,"is_vip":false,"balance":{{index}}}
                """);
        }

        rows.Append(']');
        return $$"""{ "patients": { "created": {{rows}}, "updated": [], "deleted": [] } }""";
    }

    private static string BuildAppointmentPushChanges(string providerId, IReadOnlyList<Guid> patientIds)
    {
        StringBuilder rows = new();
        rows.Append('[');

        for (int index = 0; index < patientIds.Count; index++)
        {
            if (index > 0)
                rows.Append(',');

            rows.Append($$"""
                {"id":"{{Guid.NewGuid()}}","provider_id":"{{providerId}}","patient_id":"{{patientIds[index]}}","subject":"Perf {{index}}","status":"New","start_time":"2026-08-14T08:00:00Z","end_time":"2026-08-14T08:30:00Z"}
                """);
        }

        rows.Append(']');
        return $$"""{ "appointments": { "created": {{rows}}, "updated": [], "deleted": [] } }""";
    }
}
