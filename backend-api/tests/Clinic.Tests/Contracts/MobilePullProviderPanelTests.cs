using System.Net;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobilePullProviderPanelTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MobilePullProviderPanelTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task FirstPull_DeviceSession_ReturnsAllAppointmentsAndPatients()
    {
        SeededClinic clinic = SeedMultiProviderClinic(MobileSyncScope.ProviderPanel);
        (string accessToken, string providerSessionToken) = LoginMobileCredentials(clinic.CustomerId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""
            {
              "customer_id": "{{clinic.CustomerId}}",
              "last_pulled_at": 0
            }
            """,
            bearerToken: accessToken,
            providerSessionToken: providerSessionToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal("full_clinic", data.GetProperty("appliedSyncScope").GetString());

        JsonElement changes = data.GetProperty("changes");
        HashSet<string> appointmentIds = CollectRowIds(changes, "appointments");
        HashSet<string> patientIds = CollectRowIds(changes, "patients");

        Assert.Contains(clinic.OwnAppointmentId.ToString(), appointmentIds);
        Assert.Contains(clinic.OtherAppointmentId.ToString(), appointmentIds);
        Assert.Contains(clinic.OwnPatientId.ToString(), patientIds);
        Assert.Contains(clinic.OtherPatientId.ToString(), patientIds);
    }

    [Fact]
    public async Task FirstPull_FullClinic_ReturnsAllProvidersAppointments()
    {
        SeededClinic clinic = SeedMultiProviderClinic(MobileSyncScope.FullClinic);
        (string accessToken, string providerSessionToken) = LoginMobileCredentials(clinic.CustomerId);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""
            {
              "customer_id": "{{clinic.CustomerId}}",
              "last_pulled_at": 0
            }
            """,
            bearerToken: accessToken,
            providerSessionToken: providerSessionToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement data = CorePushHttp.Data(body);
        Assert.Equal("full_clinic", data.GetProperty("appliedSyncScope").GetString());

        HashSet<string> appointmentIds = CollectRowIds(data.GetProperty("changes"), "appointments");
        Assert.Contains(clinic.OwnAppointmentId.ToString(), appointmentIds);
        Assert.Contains(clinic.OtherAppointmentId.ToString(), appointmentIds);
    }

    [Fact]
    public async Task IncrementalPull_DeviceSession_KeepsReassignedAppointment()
    {
        SeededClinic clinic = SeedMultiProviderClinic(MobileSyncScope.ProviderPanel);
        (string accessToken, string providerSessionToken) = LoginMobileCredentials(clinic.CustomerId);

        var (firstResponse, firstBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""
            {
              "customer_id": "{{clinic.CustomerId}}",
              "last_pulled_at": 0
            }
            """,
            bearerToken: accessToken,
            providerSessionToken: providerSessionToken);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        long timestamp = CorePushHttp.Data(firstBody).GetProperty("timestamp").GetInt64();

        ReassignAppointment(clinic.OwnAppointmentId, clinic.OtherProviderId);

        var (secondResponse, secondBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""
            {
              "customer_id": "{{clinic.CustomerId}}",
              "last_pulled_at": {{timestamp}}
            }
            """,
            bearerToken: accessToken,
            providerSessionToken: providerSessionToken);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        JsonElement changes = CorePushHttp.Data(secondBody).GetProperty("changes");

        Assert.True(changes.TryGetProperty("appointments", out JsonElement appointments));
        HashSet<string> deleted = [];
        if (appointments.TryGetProperty("deleted", out JsonElement appointmentDeletes))
        {
            foreach (JsonElement id in appointmentDeletes.EnumerateArray())
                deleted.Add(id.GetString()!);
        }

        Assert.DoesNotContain(clinic.OwnAppointmentId.ToString(), deleted);

        // Patients remain full-clinic — reassignment must not purge the patient row.
        HashSet<string> patientDeleted = [];
        if (changes.TryGetProperty("patients", out JsonElement patients) &&
            patients.TryGetProperty("deleted", out JsonElement patientDeletes))
        {
            foreach (JsonElement id in patientDeletes.EnumerateArray())
                patientDeleted.Add(id.GetString()!);
        }

        Assert.DoesNotContain(clinic.OwnPatientId.ToString(), patientDeleted);
    }

    private SeededClinic SeedMultiProviderClinic(MobileSyncScope syncScope)
    {
        string primaryRoleId =
            syncScope == MobileSyncScope.ProviderPanel
                ? Clinic.Domain.Auth.ProviderRoleIds.Provider
                : Clinic.Domain.Auth.ProviderRoleIds.Reception;
        AuthTestUser primary = AuthTestSeed.SeedProvider(_factory, roleId: primaryRoleId);
        DateTimeOffset now = DateTimeOffset.UtcNow.AddMinutes(-5);
        Guid otherPersonId = Guid.NewGuid();
        string otherProviderId = $"{primary.CustomerId:D}@other";
        Guid ownPatientPersonId = Guid.NewGuid();
        Guid otherPatientPersonId = Guid.NewGuid();
        Guid ownPatientId = Guid.NewGuid();
        Guid otherPatientId = Guid.NewGuid();
        Guid ownAppointmentId = Guid.NewGuid();
        Guid otherAppointmentId = Guid.NewGuid();

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        db.Persons.AddRange(
            new Person
            {
                Id = otherPersonId,
                CustomerId = primary.CustomerId,
                FirstName = "Other",
                LastName = "Doctor",
                IsActive = true,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            },
            new Person
            {
                Id = ownPatientPersonId,
                CustomerId = primary.CustomerId,
                FirstName = "Own",
                LastName = "Patient",
                IsActive = true,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            },
            new Person
            {
                Id = otherPatientPersonId,
                CustomerId = primary.CustomerId,
                FirstName = "Other",
                LastName = "Patient",
                IsActive = true,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            });

        db.Providers.Add(new Provider
        {
            Id = otherProviderId,
            CustomerId = primary.CustomerId,
            PersonId = otherPersonId,
            Username = "other",
            Password = "unused",
            Color = 7,
            RoleId = Clinic.Domain.Auth.ProviderRoleIds.Provider,
            LoginAttempts = 0,
            IsLocked = false,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        db.Patients.AddRange(
            new Patient
            {
                Id = ownPatientId,
                CustomerId = primary.CustomerId,
                PersonId = ownPatientPersonId,
                CreatedByProviderId = primary.ProviderId,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            },
            new Patient
            {
                Id = otherPatientId,
                CustomerId = primary.CustomerId,
                PersonId = otherPatientPersonId,
                CreatedByProviderId = otherProviderId,
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            });

        db.Appointments.AddRange(
            new Appointment
            {
                Id = ownAppointmentId,
                CustomerId = primary.CustomerId,
                ProviderId = primary.ProviderId,
                PatientId = ownPatientId,
                Subject = "Own checkup",
                Status = "New",
                StartTime = now,
                EndTime = now.AddMinutes(30),
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            },
            new Appointment
            {
                Id = otherAppointmentId,
                CustomerId = primary.CustomerId,
                ProviderId = otherProviderId,
                PatientId = otherPatientId,
                Subject = "Other checkup",
                Status = "New",
                StartTime = now,
                EndTime = now.AddMinutes(30),
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now
            });

        db.ProviderClinicMemberships.Add(new ProviderClinicMembership
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            CustomerId = primary.CustomerId,
            ProviderId = primary.ProviderId,
            ClinicDisplayName = "Panel Clinic",
            SyncScope = syncScope,
            ScopeVersion = syncScope == MobileSyncScope.ProviderPanel ? 2 : 1,
            IsActive = true,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        db.SaveChanges();

        return new SeededClinic(
            primary.CustomerId,
            primary.ProviderId,
            otherProviderId,
            ownAppointmentId,
            otherAppointmentId,
            ownPatientId,
            otherPatientId);
    }

    private void ReassignAppointment(Guid appointmentId, string newProviderId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Appointment appointment = db.Appointments.Single(row => row.Id == appointmentId);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        appointment.ProviderId = newProviderId;
        appointment.UpdatedAt = now;
        appointment.LastModifiedAt = now;
        db.SaveChanges();
    }

    private (string AccessToken, string ProviderSessionToken) LoginMobileCredentials(Guid customerId)
    {
        var (deviceSession, providerSession) = AuthTestSeed.IssueAuthenticatedProviderAsync(_factory, customerId)
            .GetAwaiter()
            .GetResult();
        return (deviceSession.AccessToken, providerSession.RawToken);
    }

    private static HashSet<string> CollectRowIds(JsonElement changes, string table)
    {
        HashSet<string> ids = [];
        if (!changes.TryGetProperty(table, out JsonElement tableChanges))
            return ids;

        foreach (string bucket in new[] { "created", "updated" })
        {
            if (!tableChanges.TryGetProperty(bucket, out JsonElement rows))
                continue;

            foreach (JsonElement row in rows.EnumerateArray())
            {
                if (row.TryGetProperty("id", out JsonElement id))
                    ids.Add(id.GetString() ?? id.ToString());
            }
        }

        return ids;
    }

    private sealed record SeededClinic(
        Guid CustomerId,
        string OwnProviderId,
        string OtherProviderId,
        Guid OwnAppointmentId,
        Guid OtherAppointmentId,
        Guid OwnPatientId,
        Guid OtherPatientId);
}
