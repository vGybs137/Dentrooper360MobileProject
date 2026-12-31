using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Sync;

/// <summary>
/// P1-04 trusted operator attribution on the mobile outbox.
/// Uses SQLite so tenant foreign keys and transactions are exercised.
/// </summary>
public sealed class P104OutboxAttributionTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory = new();
    private readonly HttpClient _client;
    private readonly IProviderPasswordProtector _passwordProtector = new ProviderPasswordProtector();

    public P104OutboxAttributionTests()
    {
        _client = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task PatientCreateUpdateDelete_StampTrustedOperatorAttribution()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);

        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Ada")).Response.StatusCode);
        await AssertPatientOutboxAuthor(user, patientId, SyncEntityOperation.Created);

        long timestamp = await PullTimestamp(user.CustomerId, access, session);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "update", access, session, "Ada Lovelace", timestamp)).Response.StatusCode);
        await AssertPatientOutboxAuthor(user, patientId, SyncEntityOperation.Created);

        timestamp = await PullTimestamp(user.CustomerId, access, session);
        Assert.Equal(HttpStatusCode.OK, (await PushPatientDelete(user.CustomerId, patientId, access, session, timestamp)).Response.StatusCode);
        await AssertPatientOutboxAuthor(user, patientId, SyncEntityOperation.Deleted);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Patient patient = await db.Patients.Include(item => item.Person).SingleAsync(item => item.Id == patientId);
        Assert.Equal(user.ProviderId, patient.CreatedByProviderId);
        Assert.Equal(user.ProviderId, patient.UpdatedByProviderId);
        Assert.Equal(user.ProviderId, patient.DeletedByProviderId);
        Assert.Equal(user.ProviderId, patient.Person.CreatedByProviderId);
        Assert.Equal(user.ProviderId, patient.Person.DeletedByProviderId);
    }

    [Fact]
    public async Task TwoOperatorsSharingAProvider_KeepIndependentOutboxAuthors()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId = SeedSecondOperator(first);
        Guid firstPatient = Guid.NewGuid();
        Guid secondPatient = Guid.NewGuid();

        (string firstAccess, string firstSession) = Issue(first);
        (string secondAccess, string secondSession) = Issue(first.CustomerId, first.ProviderId, secondOperatorId);

        Assert.Equal(HttpStatusCode.OK, (await PushPatient(first.CustomerId, firstPatient, "create", firstAccess, firstSession, "One")).Response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(first.CustomerId, secondPatient, "create", secondAccess, secondSession, "Two")).Response.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        MobileSyncOutbox firstRow = await db.MobileSyncOutbox.SingleAsync(item =>
            item.EntityId == firstPatient.ToString() && item.EntityType == SyncEntityType.Patient);
        MobileSyncOutbox secondRow = await db.MobileSyncOutbox.SingleAsync(item =>
            item.EntityId == secondPatient.ToString() && item.EntityType == SyncEntityType.Patient);

        Assert.Equal(first.OperatorId, firstRow.OperatorId);
        Assert.Equal(secondOperatorId, secondRow.OperatorId);
        Assert.NotEqual(firstRow.OperatorCoreId, secondRow.OperatorCoreId);
        Assert.Equal(first.ProviderId, (await db.Patients.SingleAsync(item => item.Id == firstPatient)).CreatedByProviderId);
        Assert.Equal(first.ProviderId, (await db.Patients.SingleAsync(item => item.Id == secondPatient)).CreatedByProviderId);
    }

    [Fact]
    public async Task ForgedClientAuthorAndCustomerIds_DoNotChangeAttribution()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Guid forgedOperator = Guid.NewGuid();
        Guid forgedCustomer = Guid.NewGuid();

        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "last_pulled_at": 0,
              "changes": {
                "patients": {
                  "created": [{
                    "id": "{{patientId}}",
                    "first_name": "forged",
                    "is_active": true,
                    "is_vip": false,
                    "balance": 0,
                    "operator_id": "{{forgedOperator}}",
                    "operator_core_id": "-1",
                    "customer_id": "{{forgedCustomer}}"
                  }],
                  "updated": [],
                  "deleted": []
                }
              }
            }
            """,
            bearerToken: access,
            providerSessionToken: session);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AssertPatientOutboxAuthor(user, patientId, SyncEntityOperation.Created);
    }

    [Fact]
    public async Task CrossTenantOperatorReference_CannotBePersisted()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(_factory.Services);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(_factory.Services);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        db.MobileSyncOutbox.Add(new MobileSyncOutbox
        {
            Id = Guid.NewGuid(),
            CustomerId = clinicA.CustomerId,
            EntityType = SyncEntityType.Patient,
            EntityId = Guid.NewGuid().ToString(),
            Operation = SyncEntityOperation.Created,
            Status = SyncOperationStatus.Pending,
            CreatedAt = _factory.Clock.GetUtcNow(),
            OperatorId = clinicB.OperatorId,
            OperatorCoreId = "foreign",
            OperatorSessionId = Guid.NewGuid()
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task DifferentOperators_CannotModifyTheSamePendingEntity()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId = SeedSecondOperator(first);
        Guid patientId = Guid.NewGuid();
        (string firstAccess, string firstSession) = Issue(first);
        (string secondAccess, string secondSession) = Issue(first.CustomerId, first.ProviderId, secondOperatorId);

        Assert.Equal(HttpStatusCode.OK, (await PushPatient(first.CustomerId, patientId, "create", firstAccess, firstSession, "Owner")).Response.StatusCode);
        long timestamp = await PullTimestamp(first.CustomerId, secondAccess, secondSession);
        var (response, body) = await PushPatient(first.CustomerId, patientId, "update", secondAccess, secondSession, "Intruder", timestamp);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("MOBILE_SYNC_PENDING_AUTHOR_CONFLICT", CorePushHttp.ErrorCodes(body));

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Patient patient = await db.Patients.Include(item => item.Person).SingleAsync(item => item.Id == patientId);
        Assert.Equal("Owner", patient.Person.FirstName);
        MobileSyncOutbox outbox = await db.MobileSyncOutbox.SingleAsync(item =>
            item.EntityId == patientId.ToString() && item.EntityType == SyncEntityType.Patient);
        Assert.Equal(first.OperatorId, outbox.OperatorId);
        Assert.Equal(SyncEntityOperation.Created, outbox.Operation);
    }

    [Fact]
    public async Task SameOperator_MergesCreateThenUpdateWithoutChangingAuthor()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);

        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Merge")).Response.StatusCode);
        DateTimeOffset createdAt;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            createdAt = (await db.MobileSyncOutbox.SingleAsync(item => item.EntityId == patientId.ToString())).CreatedAt;
        }

        long timestamp = await PullTimestamp(user.CustomerId, access, session);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "update", access, session, "Merged", timestamp)).Response.StatusCode);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> rows = await verifyDb.MobileSyncOutbox
            .Where(item => item.CustomerId == user.CustomerId && item.EntityId == patientId.ToString())
            .ToListAsync();
        MobileSyncOutbox row = Assert.Single(rows);
        Assert.Equal(SyncEntityOperation.Created, row.Operation);
        Assert.Equal(user.OperatorId, row.OperatorId);
        Assert.Equal(createdAt, row.CreatedAt);
    }

    [Fact]
    public async Task Attribution_SurvivesRetryAndAcknowledgement()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Ack")).Response.StatusCode);

        var firstPull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Guid batchId = CorePushHttp.Data(firstPull.Body).GetProperty("batchId").GetGuid();
        JsonElement patientPayload = CorePushHttp.Data(firstPull.Body)
            .GetProperty("changes").GetProperty("patients").GetProperty("created")[0];
        Assert.Equal(user.OperatorId.ToString("D"), patientPayload.GetProperty("operator_id").GetString());
        Assert.False(string.IsNullOrWhiteSpace(patientPayload.GetProperty("operator_core_id").GetString()));
        Assert.NotEqual("-1", patientPayload.GetProperty("operator_core_id").GetString());

        var secondPull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Assert.Equal(batchId, CorePushHttp.Data(secondPull.Body).GetProperty("batchId").GetGuid());

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Assert.All(
                await db.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
                item =>
                {
                    Assert.Equal(user.OperatorId, item.OperatorId);
                    Assert.Equal(SyncOperationStatus.Processing, item.Status);
                    Assert.Equal(batchId, item.BatchId);
                });
        }

        Guid personId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            personId = (await db.Patients.SingleAsync(item => item.Id == patientId)).PersonId;
        }

        string personOperationId = CorePushHttp.PullOperationId(firstPull.Body, "persons", personId.ToString());
        string patientOperationId = CorePushHttp.PullOperationId(firstPull.Body, "patients", patientId.ToString());

        var ack = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person-ack" },
                { "operation_id": "{{patientOperationId}}", "table": "patients", "mobile_id": "{{patientId}}", "core_id": "core-patient-ack" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.OK, ack.Response.StatusCode);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.All(
            await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item =>
            {
                Assert.Equal(user.OperatorId, item.OperatorId);
                Assert.Equal(SyncOperationStatus.Completed, item.Status);
            });
    }

    [Fact]
    public async Task DisabledOperator_CannotSubmitNewMutations()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        (string access, string session) = Issue(user);
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
            operatorAccount.IsActive = false;
            await db.SaveChangesAsync();
        }

        var (response, _) = await PushPatient(user.CustomerId, Guid.NewGuid(), "create", access, session, "Disabled");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Empty(await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync());
    }

    [Fact]
    public async Task LegacyUnattributedOperations_AreNotClaimedOrReassigned()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid personId = Guid.NewGuid();
        Guid outboxId = Guid.NewGuid();
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            db.Persons.Add(new Person
            {
                Id = personId,
                CustomerId = user.CustomerId,
                FirstName = "Legacy",
                IsActive = true,
                CreatedAt = _factory.Clock.GetUtcNow(),
                LastSyncedAt = _factory.Clock.GetUtcNow()
            });
            db.MobileSyncOutbox.Add(new MobileSyncOutbox
            {
                Id = outboxId,
                CustomerId = user.CustomerId,
                EntityType = SyncEntityType.Person,
                EntityId = personId.ToString(),
                Operation = SyncEntityOperation.Created,
                Status = SyncOperationStatus.Pending,
                CreatedAt = _factory.Clock.GetUtcNow()
            });
            await db.SaveChangesAsync();
        }

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons"] }""");
        Assert.Equal(HttpStatusCode.OK, pull.Response.StatusCode);
        Assert.Equal(0, CorePushHttp.Data(pull.Body).GetProperty("createdCount").GetInt32());

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        MobileSyncOutbox row = await verifyDb.MobileSyncOutbox.SingleAsync(item => item.Id == outboxId);
        Assert.Equal(SyncOperationStatus.Pending, row.Status);
        Assert.Null(row.OperatorId);
        Assert.Null(row.OperatorCoreId);
        Assert.Null(row.OperatorSessionId);
    }

    [Fact]
    public async Task SessionLogoutAfterAcceptance_DoesNotDeletePendingOperations()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Logout")).Response.StatusCode);

        var (logout, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            "{}",
            bearerToken: access,
            providerSessionToken: session);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> rows = await db.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, item =>
        {
            Assert.Equal(user.OperatorId, item.OperatorId);
            Assert.Equal(SyncOperationStatus.Pending, item.Status);
            Assert.NotNull(item.OperatorSessionId);
        });
    }

    [Fact]
    public async Task SessionExpirationAndDeletionAfterAcceptance_DoesNotDeletePendingOperations()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Expire")).Response.StatusCode);

        Guid originalSessionId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            originalSessionId = (await db.MobileSyncOutbox.FirstAsync(item => item.CustomerId == user.CustomerId)).OperatorSessionId!.Value;
            db.OperatorSessions.RemoveRange(db.OperatorSessions.Where(item => item.CustomerId == user.CustomerId));
            await db.SaveChangesAsync();
        }

        _factory.Clock.Advance(TimeSpan.FromDays(7).Add(TimeSpan.FromSeconds(1)));

        var (expiredPush, _) = await PushPatient(user.CustomerId, Guid.NewGuid(), "create", access, session, "AfterExpiry");
        Assert.Equal(HttpStatusCode.Unauthorized, expiredPush.StatusCode);

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Assert.Equal(HttpStatusCode.OK, pull.Response.StatusCode);
        JsonElement patientPayload = CorePushHttp.Data(pull.Body)
            .GetProperty("changes").GetProperty("patients").GetProperty("created")[0];
        Assert.Equal(user.OperatorId.ToString("D"), patientPayload.GetProperty("operator_id").GetString());

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Empty(await verifyDb.OperatorSessions.Where(item => item.CustomerId == user.CustomerId).ToListAsync());
        List<MobileSyncOutbox> rows = await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, item =>
        {
            Assert.Equal(user.OperatorId, item.OperatorId);
            Assert.Equal(originalSessionId, item.OperatorSessionId);
        });
    }

    [Fact]
    public async Task LockedOperator_CannotSubmitNewMutations()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        (string access, string session) = Issue(user);
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
            operatorAccount.LockedUntil = _factory.Clock.GetUtcNow().AddMinutes(15);
            await db.SaveChangesAsync();
        }

        var (response, _) = await PushPatient(user.CustomerId, Guid.NewGuid(), "create", access, session, "Locked");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Empty(await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync());
    }

    [Fact]
    public async Task FailedPush_RollsBackClinicalMutationAndOutbox()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId = SeedSecondOperator(first);
        Guid patientId = Guid.NewGuid();
        (string firstAccess, string firstSession) = Issue(first);
        (string secondAccess, string secondSession) = Issue(first.CustomerId, first.ProviderId, secondOperatorId);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(first.CustomerId, patientId, "create", firstAccess, firstSession, "Rollback")).Response.StatusCode);

        long timestamp = await PullTimestamp(first.CustomerId, secondAccess, secondSession);
        var (response, _) = await PushPatient(first.CustomerId, patientId, "update", secondAccess, secondSession, "Should Roll Back", timestamp);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Patient patient = await db.Patients.Include(item => item.Person).SingleAsync(item => item.Id == patientId);
        Assert.Equal("Rollback", patient.Person.FirstName);
        Assert.Equal(2, await db.MobileSyncOutbox.CountAsync(item => item.CustomerId == first.CustomerId));
    }

    [Fact]
    public async Task ConcurrentMutations_PreserveASingleTrustedAuthor()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId = SeedSecondOperator(first);
        Guid patientId = Guid.NewGuid();
        (string firstAccess, string firstSession) = Issue(first);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(first.CustomerId, patientId, "create", firstAccess, firstSession, "Concurrent")).Response.StatusCode);

        (string secondAccess, string secondSession) = Issue(first.CustomerId, first.ProviderId, secondOperatorId);
        long timestamp = await PullTimestamp(first.CustomerId, firstAccess, firstSession);

        Task<(HttpResponseMessage Response, JsonDocument Body)> firstUpdate =
            PushPatient(first.CustomerId, patientId, "update", firstAccess, firstSession, "First Wins", timestamp);
        Task<(HttpResponseMessage Response, JsonDocument Body)> secondUpdate =
            PushPatient(first.CustomerId, patientId, "update", secondAccess, secondSession, "Second Loses", timestamp);
        await Task.WhenAll(firstUpdate, secondUpdate);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        MobileSyncOutbox row = await db.MobileSyncOutbox.SingleAsync(item =>
            item.EntityType == SyncEntityType.Patient && item.EntityId == patientId.ToString());
        Assert.Equal(first.OperatorId, row.OperatorId);
        Assert.NotEqual(secondOperatorId, row.OperatorId);
    }

    [Fact]
    public async Task AppointmentMutation_RecordsOperatorSeparatelyFromClinicalProvider()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        string providerCoreId = "provappt";
        await SeedClinicalGraph(user.CustomerId, personId, patientId, providerCoreId, user.ProviderId);

        (string access, string session) = Issue(user);
        var (response, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "last_pulled_at": 0,
              "changes": {
                "appointments": {
                  "created": [{
                    "id": "{{appointmentId}}",
                    "provider_id": "{{user.ProviderId}}",
                    "patient_id": "{{patientId}}",
                    "subject": "attribution",
                    "status": "New",
                    "start_time": "2026-08-14T08:00:00Z",
                    "end_time": "2026-08-14T08:30:00Z"
                  }],
                  "updated": [],
                  "deleted": []
                }
              }
            }
            """,
            bearerToken: access,
            providerSessionToken: session);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Appointment appointment = await db.Appointments.SingleAsync(item => item.Id == appointmentId);
        MobileSyncOutbox outbox = await db.MobileSyncOutbox.SingleAsync(item =>
            item.EntityType == SyncEntityType.Appointment && item.EntityId == appointmentId.ToString());
        Assert.Equal(user.ProviderId, appointment.CreatedByProviderId);
        Assert.Equal(user.OperatorId, outbox.OperatorId);
        Assert.Null(outbox.BranchId);

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["appointments"] }""");
        JsonElement payload = CorePushHttp.Data(pull.Body)
            .GetProperty("changes").GetProperty("appointments").GetProperty("created")[0];
        Assert.Equal(user.OperatorId.ToString("D"), payload.GetProperty("operator_id").GetString());
        Assert.NotEqual("-1", payload.GetProperty("operator_core_id").GetString());
    }

    private async Task AssertPatientOutboxAuthor(
        AuthTestUser user,
        Guid patientId,
        SyncEntityOperation operation)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Operator operatorAccount = await db.Operators.SingleAsync(item => item.Id == user.OperatorId);
        Patient patient = await db.Patients.SingleAsync(item => item.Id == patientId);
        MobileSyncOutbox patientRow = await db.MobileSyncOutbox.SingleAsync(item =>
            item.EntityType == SyncEntityType.Patient && item.EntityId == patientId.ToString());
        MobileSyncOutbox personRow = await db.MobileSyncOutbox.SingleAsync(item =>
            item.EntityType == SyncEntityType.Person && item.EntityId == patient.PersonId.ToString());

        Assert.Equal(operation, patientRow.Operation);
        Assert.Equal(operation, personRow.Operation);
        Assert.Equal(user.OperatorId, patientRow.OperatorId);
        Assert.Equal(user.OperatorId, personRow.OperatorId);
        Assert.Equal(operatorAccount.CoreId, patientRow.OperatorCoreId);
        Assert.Equal(operatorAccount.CoreId, personRow.OperatorCoreId);
        Assert.NotNull(patientRow.OperatorSessionId);
        Assert.Null(patientRow.BranchId);
    }

    private Guid SeedSecondOperator(AuthTestUser first)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Guid operatorId = AuthTestSeed.SeedLinkedOperator(
            db,
            first.CustomerId,
            first.ProviderId,
            "bea",
            _passwordProtector.NormalizeCoreSha256Hex(_passwordProtector.ComputeCoreSha256Hex("other-secret")),
            _factory.Clock.GetUtcNow(),
            coreId: "op-bea");
        db.SaveChanges();
        return operatorId;
    }

    private (string Access, string Session) Issue(AuthTestUser user) =>
        Issue(user.CustomerId, user.ProviderId, user.OperatorId);

    private (string Access, string Session) Issue(Guid customerId, string providerId, Guid operatorId)
    {
        Guid deviceId = Guid.NewGuid();
        DeviceSessionTokens deviceSession = AuthTestSeed.IssueDeviceSessionAsync(
            _factory.Services,
            customerId,
            deviceId).GetAwaiter().GetResult();

        using IServiceScope scope = _factory.Services.CreateScope();
        IOperatorSessionService sessions = scope.ServiceProvider.GetRequiredService<IOperatorSessionService>();
        IssuedOperatorSession issued = sessions.IssueAsync(
            providerId,
            customerId,
            deviceSession.RegistrationId,
            deviceId,
            deviceSession.SessionId,
            operatorId,
            CancellationToken.None).GetAwaiter().GetResult()
            ?? throw new InvalidOperationException("Operator session issuance was refused.");

        return (deviceSession.AccessToken, issued.RawToken);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> PushPatient(
        Guid customerId,
        Guid patientId,
        string operation,
        string access,
        string session,
        string firstName,
        long lastPulledAt = 0)
    {
        string created = operation == "create"
            ? $$"""[{"id":"{{patientId}}","first_name":"{{firstName}}","is_active":true,"is_vip":false,"balance":0}]"""
            : "[]";
        string updated = operation == "update"
            ? $$"""[{"id":"{{patientId}}","first_name":"{{firstName}}","is_active":true,"is_vip":false,"balance":0}]"""
            : "[]";
        return await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{lastPulledAt}},
              "changes": {
                "patients": {
                  "created": {{created}},
                  "updated": {{updated}},
                  "deleted": []
                }
              }
            }
            """,
            bearerToken: access,
            providerSessionToken: session);
    }

    private async Task<(HttpResponseMessage Response, JsonDocument Body)> PushPatientDelete(
        Guid customerId,
        Guid patientId,
        string access,
        string session,
        long lastPulledAt)
    {
        return await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/push",
            $$"""
            {
              "customer_id": "{{customerId}}",
              "last_pulled_at": {{lastPulledAt}},
              "changes": {
                "patients": {
                  "created": [],
                  "updated": [],
                  "deleted": ["{{patientId}}"]
                }
              }
            }
            """,
            bearerToken: access,
            providerSessionToken: session);
    }

    private async Task<long> PullTimestamp(Guid customerId, string access, string session)
    {
        var (_, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/sync/mobile/pull",
            $$"""{ "customer_id": "{{customerId}}", "last_pulled_at": 0 }""",
            bearerToken: access,
            providerSessionToken: session);
        return CorePushHttp.Data(body).GetProperty("timestamp").GetInt64();
    }

    private async Task SeedClinicalGraph(
        Guid customerId,
        Guid personId,
        Guid patientId,
        string providerCoreId,
        string providerId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DateTimeOffset now = _factory.Clock.GetUtcNow();
        db.Persons.Add(new Person
        {
            Id = personId,
            CustomerId = customerId,
            FirstName = "Pat",
            IsActive = true,
            CreatedAt = now,
            LastSyncedAt = now
        });
        db.Patients.Add(new Patient
        {
            Id = patientId,
            CustomerId = customerId,
            PersonId = personId,
            CreatedByProviderId = providerId,
            CreatedAt = now,
            LastSyncedAt = now
        });
        if (!await db.Providers.AnyAsync(item => item.Id == providerId))
        {
            db.Providers.Add(new Provider
            {
                Id = providerId,
                CustomerId = customerId,
                CoreId = providerCoreId,
                PersonId = personId,
                Username = "graph",
                Password = "secret",
                RoleId = Clinic.Domain.Auth.ProviderRoleIds.Provider,
                CreatedAt = now,
                LastSyncedAt = now
            });
        }

        await db.SaveChangesAsync();
    }
}
