using System.Net;
using System.Text.Json;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class CorePullAckEngineTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CorePullAckEngineTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Pull_PersonsOnly_DoesNotReturnPatients()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        SeedPerson(customerId, personId, "Ada");
        SeedPatient(customerId, patientId, personId);
        SeedOutbox(customerId, SyncEntityType.Person, personId, SyncEntityOperation.Created);
        SeedOutbox(customerId, SyncEntityType.Patient, patientId, SyncEntityOperation.Created);

        var (response, body) = await CorePushHttp.PostPullAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "tables": ["persons"]
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonElement changes = CorePushHttp.Data(body).GetProperty("changes");
        Assert.True(changes.TryGetProperty("persons", out _));
        Assert.False(changes.TryGetProperty("patients", out _));
        Assert.Equal(1, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
    }

    [Fact]
    public async Task Pull_EmptyTables_IncludesAllPendingTypes()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        Guid providerPersonId = Guid.NewGuid();

        SeedPerson(customerId, personId, "Pat");
        SeedPerson(customerId, providerPersonId, "Doc");
        SeedPatient(customerId, patientId, personId);
        SeedAppointment(customerId, appointmentId, providerPersonId);
        SeedOutbox(customerId, SyncEntityType.Person, personId, SyncEntityOperation.Created);
        SeedOutbox(customerId, SyncEntityType.Patient, patientId, SyncEntityOperation.Created);
        SeedOutbox(customerId, SyncEntityType.Appointment, appointmentId, SyncEntityOperation.Created);

        var (_, body) = await CorePushHttp.PostPullAsync(_client, $$"""
            { "customer_id": "{{customerId}}", "tables": [] }
            """);

        JsonElement changes = CorePushHttp.Data(body).GetProperty("changes");
        Assert.True(changes.TryGetProperty("persons", out _));
        Assert.True(changes.TryGetProperty("patients", out _));
        Assert.True(changes.TryGetProperty("appointments", out _));

        List<string> keys = [.. changes.EnumerateObject().Select(property => property.Name)];
        Assert.Equal(["persons", "patients", "appointments"], keys);
    }

    [Fact]
    public async Task Pull_WithoutAck_ReturnsSameBatch()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        SeedPerson(customerId, personId, "Ada");
        SeedOutbox(customerId, SyncEntityType.Person, personId, SyncEntityOperation.Created);

        var first = await CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""");
        var second = await CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""");

        Guid batchId = CorePushHttp.Data(first.Body).GetProperty("batchId").GetGuid();
        Assert.Equal(batchId, CorePushHttp.Data(second.Body).GetProperty("batchId").GetGuid());
        Assert.NotEqual(Guid.Empty, batchId);
    }

    [Fact]
    public async Task Ack_Created_SetsCoreIdAndLastSyncedAt()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        SeedPerson(customerId, personId, "Ada");
        SeedOutbox(customerId, SyncEntityType.Person, personId, SyncEntityOperation.Created);

        var pull = await CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        string operationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());

        var ack = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{batchId}}",
              "created": [{ "operation_id": "{{operationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person-1" }]
            }
            """);

        Assert.Equal(HttpStatusCode.OK, ack.Response.StatusCode);
        Assert.Equal(1, CorePushHttp.Data(ack.Body).GetProperty("createdCount").GetInt32());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Person person = db.Persons.Single(item => item.Id == personId);
            Assert.Equal("core-person-1", person.CoreId);
            Assert.True(person.LastSyncedAt > SyncServerScope.ServerCreatedAt);

            MobileSyncOutbox outbox = db.MobileSyncOutbox.Single(item => item.EntityId == personId.ToString());
            Assert.Equal(SyncOperationStatus.Completed, outbox.Status);
        }

        var secondPull = await CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""");
        Assert.Equal(0, CorePushHttp.Data(secondPull.Body).GetProperty("createdCount").GetInt32());
    }

    [Fact]
    public async Task Ack_MissingLiveRow_IsRowLevelError()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        SeedOutbox(customerId, SyncEntityType.Person, personId, SyncEntityOperation.Created);

        var pull = await CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Guid operationId;
        using (var lookup = _factory.Services.CreateScope())
        {
            var lookupDb = lookup.ServiceProvider.GetRequiredService<ClinicDbContext>();
            operationId = lookupDb.MobileSyncOutbox.Single(item => item.EntityId == personId.ToString()).Id;
        }

        var ack = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{batchId}}",
              "created": [{ "operation_id": "{{operationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-missing" }]
            }
            """);

        Assert.Equal(HttpStatusCode.OK, ack.Response.StatusCode);
        Assert.Contains("ACK_LIVE_ROW_MISSING", CorePushHttp.ErrorCodes(ack.Body));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(SyncOperationStatus.Error, db.MobileSyncOutbox.Single(item => item.EntityId == personId.ToString()).Status);
        Assert.False(db.Persons.Any(item => item.Id == personId));
    }

    [Fact]
    public async Task Ack_Error_DoesNotStampLastSyncedAt()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        SeedPerson(customerId, personId, "Ada");
        DateTimeOffset originalSync = SyncServerScope.ServerCreatedAt;
        SeedOutbox(customerId, SyncEntityType.Person, personId, SyncEntityOperation.Created);

        var pull = await CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        string operationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());

        await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{batchId}}",
              "errors": [{ "operation_id": "{{operationId}}", "table": "persons", "mobile_id": "{{personId}}", "code": "CORE_REJECTED", "message": "invalid" }]
            }
            """);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Person person = db.Persons.Single(item => item.Id == personId);
        Assert.Equal(originalSync, person.LastSyncedAt);
        Assert.Null(person.CoreId);
        Assert.Equal(SyncOperationStatus.Error, db.MobileSyncOutbox.Single(item => item.EntityId == personId.ToString()).Status);
    }

    [Fact]
    public async Task Ack_Conflict_DoesNotChangeLiveRow()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        SeedPerson(customerId, personId, "Ada");
        SeedOutbox(customerId, SyncEntityType.Person, personId, SyncEntityOperation.Updated);

        var pull = await CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        string operationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());

        await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{batchId}}",
              "conflicts": [{ "operation_id": "{{operationId}}", "table": "persons", "mobile_id": "{{personId}}", "code": "CONFLICT", "message": "core wins" }]
            }
            """);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Person person = db.Persons.Single(item => item.Id == personId);
        Assert.Equal("Ada", person.FirstName);
        Assert.Equal(SyncServerScope.ServerCreatedAt, person.LastSyncedAt);
        Assert.Equal(SyncOperationStatus.Conflict, db.MobileSyncOutbox.Single(item => item.EntityId == personId.ToString()).Status);
    }

    private void SeedPerson(Guid customerId, Guid personId, string firstName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.Persons.Add(new Person
        {
            Id = personId,
            CustomerId = customerId,
            FirstName = firstName,
            IsActive = true,
            CreatedAt = SyncServerScope.ServerCreatedAt,
            LastSyncedAt = SyncServerScope.ServerCreatedAt
        });
        db.SaveChanges();
    }

    private void SeedPatient(Guid customerId, Guid patientId, Guid personId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.Patients.Add(new Patient
        {
            Id = patientId,
            CustomerId = customerId,
            PersonId = personId,
            CreatedByProviderId = SyncServerScope.ServerId,
            CreatedAt = SyncServerScope.ServerCreatedAt,
            LastSyncedAt = SyncServerScope.ServerCreatedAt
        });
        db.SaveChanges();
    }

    private void SeedAppointment(Guid customerId, Guid appointmentId, Guid providerPersonId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        string providerId = CoreSyncIdHelper.BuildId(customerId, "prov-1");
        db.Providers.Add(new Provider
        {
            Id = providerId,
            CustomerId = customerId,
            CoreId = "prov-1",
            PersonId = providerPersonId,
            Username = "doc",
            Password = "secret",
            RoleId = Clinic.Domain.Auth.ProviderRoleIds.Provider,
            CreatedAt = SyncServerScope.ServerCreatedAt,
            LastSyncedAt = SyncServerScope.ServerCreatedAt
        });
        db.Appointments.Add(new Appointment
        {
            Id = appointmentId,
            CustomerId = customerId,
            ProviderId = providerId,
            Subject = "Checkup",
            Status = "New",
            StartTime = SyncServerScope.ServerCreatedAt,
            EndTime = SyncServerScope.ServerCreatedAt.AddHours(1),
            CreatedAt = SyncServerScope.ServerCreatedAt,
            LastSyncedAt = SyncServerScope.ServerCreatedAt
        });
        db.SaveChanges();
    }

    private void SeedOutbox(
        Guid customerId,
        SyncEntityType entityType,
        Guid entityId,
        SyncEntityOperation operation)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        (Guid operatorId, string operatorCoreId, Guid sessionId) =
            OutboxAttributionSeed.Ensure(_factory.Services, customerId);
        db.MobileSyncOutbox.Add(new MobileSyncOutbox
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            EntityType = entityType,
            EntityId = entityId.ToString(),
            Operation = operation,
            Status = SyncOperationStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow,
            OperatorId = operatorId,
            OperatorCoreId = operatorCoreId,
            OperatorSessionId = sessionId
        });
        db.SaveChanges();
    }
}
