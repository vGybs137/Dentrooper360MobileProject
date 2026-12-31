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
/// P1-04 outbox integrity and attribution remediation (REV-401 through REV-407).
/// Uses SQLite so unique indexes, tenant foreign keys and transactions are exercised.
/// </summary>
public sealed class P104RemediationTests : IDisposable
{
    private readonly SqliteAuthWebApplicationFactory _factory = new();
    private readonly HttpClient _client;
    private readonly IProviderPasswordProtector _passwordProtector = new ProviderPasswordProtector();

    public P104RemediationTests()
    {
        _client = _factory.CreateClientAndInitializeSqlite();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task ClaimedPayload_IsIdenticalAcrossRetries()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Freeze")).Response.StatusCode);

        var first = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        var second = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");

        Assert.Equal(
            CorePushHttp.Data(first.Body).GetProperty("changes").GetRawText(),
            CorePushHttp.Data(second.Body).GetProperty("changes").GetRawText());
        Assert.Equal(
            CorePushHttp.Data(first.Body).GetProperty("batchId").GetGuid(),
            CorePushHttp.Data(second.Body).GetProperty("batchId").GetGuid());

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.All(
            await db.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item =>
            {
                Assert.Equal(SyncOperationStatus.Processing, item.Status);
                Assert.False(string.IsNullOrWhiteSpace(item.ClaimedPayload));
            });
    }

    [Fact]
    public async Task SameOperatorChangeAfterClaim_DoesNotMutateFrozenPayload()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Original")).Response.StatusCode);

        var first = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        JsonElement original = CorePushHttp.Data(first.Body)
            .GetProperty("changes").GetProperty("persons").GetProperty("created")[0];
        Assert.Equal("Original", original.GetProperty("first_name").GetString());
        string operationId = original.GetProperty("operation_id").GetString()!;

        long timestamp = await PullTimestamp(user.CustomerId, access, session);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "update", access, session, "Later", timestamp)).Response.StatusCode);

        var retry = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        JsonElement retried = CorePushHttp.Data(retry.Body)
            .GetProperty("changes").GetProperty("persons").GetProperty("created")[0];
        Assert.Equal("Original", retried.GetProperty("first_name").GetString());
        Assert.Equal(operationId, retried.GetProperty("operation_id").GetString());

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(1, await db.MobileSyncOutbox.CountAsync(item =>
            item.CustomerId == user.CustomerId &&
            item.EntityType == SyncEntityType.Person &&
            item.Status == SyncOperationStatus.Pending));
        Assert.Equal(1, await db.MobileSyncOutbox.CountAsync(item =>
            item.CustomerId == user.CustomerId &&
            item.EntityType == SyncEntityType.Person &&
            item.Status == SyncOperationStatus.Processing));
        Person person = await db.Persons.SingleAsync(item => item.CustomerId == user.CustomerId && item.FirstName == "Later");
        Assert.Equal("Later", person.FirstName);
    }

    [Fact]
    public async Task DifferentOperators_CannotOwnTheSamePendingEntity()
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
        Assert.All(
            await db.MobileSyncOutbox.Where(item => item.CustomerId == first.CustomerId).ToListAsync(),
            item => Assert.Equal(first.OperatorId, item.OperatorId));
    }

    [Fact]
    public async Task DifferentBranchContexts_AreNotMerged()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Branch")).Response.StatusCode);

        Guid originalBranch = Guid.NewGuid();
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            foreach (MobileSyncOutbox row in await db.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync())
                row.BranchId = originalBranch;
            await db.SaveChangesAsync();
        }

        long timestamp = await PullTimestamp(user.CustomerId, access, session);
        var (response, body) = await PushPatient(user.CustomerId, patientId, "update", access, session, "OtherBranch", timestamp);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("MOBILE_SYNC_PENDING_AUTHOR_CONFLICT", CorePushHttp.ErrorCodes(body));

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Patient patient = await verifyDb.Patients.Include(item => item.Person).SingleAsync(item => item.Id == patientId);
        Assert.Equal("Branch", patient.Person.FirstName);
        Assert.All(
            await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item => Assert.Equal(originalBranch, item.BranchId));
    }

    [Fact]
    public async Task SameOperator_CanMergeAcrossLoginSessions()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string firstAccess, string firstSession) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", firstAccess, firstSession, "SessionA")).Response.StatusCode);

        Guid originalSessionId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            originalSessionId = (await db.MobileSyncOutbox.FirstAsync(item => item.CustomerId == user.CustomerId)).OperatorSessionId!.Value;
        }

        (string secondAccess, string secondSession) = Issue(user);
        long timestamp = await PullTimestamp(user.CustomerId, secondAccess, secondSession);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "update", secondAccess, secondSession, "SessionB", timestamp)).Response.StatusCode);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> rows = await verifyDb.MobileSyncOutbox
            .Where(item => item.CustomerId == user.CustomerId && item.EntityId == patientId.ToString())
            .ToListAsync();
        MobileSyncOutbox row = Assert.Single(rows);
        Assert.Equal(SyncEntityOperation.Created, row.Operation);
        Assert.Equal(originalSessionId, row.OperatorSessionId);
        Assert.Equal(user.OperatorId, row.OperatorId);
    }

    [Fact]
    public async Task ConcurrentOperators_CannotEstablishDuplicatePendingOwnership()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId = SeedSecondOperator(first);
        Guid patientId = Guid.NewGuid();
        (string firstAccess, string firstSession) = Issue(first);
        (string secondAccess, string secondSession) = Issue(first.CustomerId, first.ProviderId, secondOperatorId);

        Task<(HttpResponseMessage Response, JsonDocument Body)> firstCreate =
            PushPatient(first.CustomerId, patientId, "create", firstAccess, firstSession, "First");
        Task<(HttpResponseMessage Response, JsonDocument Body)> secondCreate =
            PushPatient(first.CustomerId, patientId, "create", secondAccess, secondSession, "Second");
        await Task.WhenAll(firstCreate, secondCreate);

        HttpStatusCode[] statuses = [(await firstCreate).Response.StatusCode, (await secondCreate).Response.StatusCode];
        Assert.Equal(1, statuses.Count(status => status == HttpStatusCode.OK));
        Assert.Equal(1, statuses.Count(status => status == HttpStatusCode.Conflict));

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> pending = await db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == first.CustomerId &&
                item.EntityType == SyncEntityType.Patient &&
                item.EntityId == patientId.ToString() &&
                item.Status == SyncOperationStatus.Pending)
            .ToListAsync();
        Assert.Single(pending);
        Assert.True(pending[0].OperatorId == first.OperatorId || pending[0].OperatorId == secondOperatorId);
    }

    [Fact]
    public async Task ConcurrentClaims_KeepASingleProcessingOwner()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Claim")).Response.StatusCode);

        Task<(HttpResponseMessage Response, JsonDocument Body)> firstPull =
            CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Task<(HttpResponseMessage Response, JsonDocument Body)> secondPull =
            CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        await Task.WhenAll(firstPull, secondPull);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> processing = await db.MobileSyncOutbox
            .Where(item => item.CustomerId == user.CustomerId && item.Status == SyncOperationStatus.Processing)
            .ToListAsync();
        Assert.Equal(2, processing.Count);
        Assert.Single(processing.Select(item => item.BatchId).Distinct());
        Assert.All(processing, item => Assert.False(string.IsNullOrWhiteSpace(item.ClaimedPayload)));
    }

    [Fact]
    public async Task UniquePendingIndex_RejectsASecondOpenPendingRow()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid entityId = Guid.NewGuid();

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        string operatorCoreId = (await db.Operators.SingleAsync(item => item.Id == user.OperatorId)).CoreId;
        db.MobileSyncOutbox.Add(PendingRow(user, entityId, operatorCoreId));
        await db.SaveChangesAsync();
        db.MobileSyncOutbox.Add(PendingRow(user, entityId, operatorCoreId));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Acknowledgement_RequiresBoundOperationId()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "AckId")).Response.StatusCode);

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Guid personId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            personId = (await db.Patients.SingleAsync(item => item.Id == patientId)).PersonId;
        }

        string personOperationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());
        string patientOperationId = CorePushHttp.PullOperationId(pull.Body, "patients", patientId.ToString());

        var missing = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person" },
                { "table": "patients", "mobile_id": "{{patientId}}", "core_id": "core-patient" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missing.Response.StatusCode);
        Assert.Contains("ACK_OPERATION_ID_REQUIRED", CorePushHttp.ErrorCodes(missing.Body));

        var forged = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{Guid.NewGuid()}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, forged.Response.StatusCode);
        Assert.Contains("ACK_OPERATION_FORGED", CorePushHttp.ErrorCodes(forged.Body));

        var mismatch = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{personOperationId}}", "table": "patients", "mobile_id": "{{patientId}}", "core_id": "core-patient" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, mismatch.Response.StatusCode);
        Assert.Contains("ACK_OPERATION_MISMATCH", CorePushHttp.ErrorCodes(mismatch.Body));

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Assert.All(
                await db.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
                item => Assert.Equal(SyncOperationStatus.Processing, item.Status));
        }

        var bound = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person" },
                { "operation_id": "{{patientOperationId}}", "table": "patients", "mobile_id": "{{patientId}}", "core_id": "core-patient" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.OK, bound.Response.StatusCode);
    }

    [Fact]
    public async Task TemporaryAttributionPendingAck_LeavesProcessingAndDoesNotComplete()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Hold")).Response.StatusCode);

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Guid personId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            personId = (await db.Patients.SingleAsync(item => item.Id == patientId)).PersonId;
        }

        string personOperationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());
        string patientOperationId = CorePushHttp.PullOperationId(pull.Body, "patients", patientId.ToString());

        var ack = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "errors": [
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personId}}", "code": "CORE_APPLY_ATTRIBUTION_PENDING", "message": "pending" },
                { "operation_id": "{{patientOperationId}}", "table": "patients", "mobile_id": "{{patientId}}", "code": "CORE_APPLY_ATTRIBUTION_PENDING", "message": "pending" }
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
                Assert.Equal(SyncOperationStatus.Processing, item.Status);
                Assert.False(string.IsNullOrWhiteSpace(item.ClaimedPayload));
            });
        Patient patient = await verifyDb.Patients.SingleAsync(item => item.Id == patientId);
        Assert.Null(patient.CoreId);
    }

    [Fact]
    public async Task ClosedDispatchGate_DoesNotClaimClinicalOperations()
    {
        await using var closed = new SqliteAuthWebApplicationFactory(clinicalApplyEnabled: false);
        HttpClient client = closed.CreateClientAndInitializeSqlite();
        AuthTestUser user = AuthTestSeed.SeedProvider(closed.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(closed, user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(client, user.CustomerId, patientId, "create", access, session, "Closed")).Response.StatusCode);

        var pull = await CorePushHttp.PostPullAsync(
            client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Assert.Equal(HttpStatusCode.OK, pull.Response.StatusCode);
        Assert.Equal(0, CorePushHttp.Data(pull.Body).GetProperty("createdCount").GetInt32());
        Assert.Equal(Guid.Empty, CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid());

        using IServiceScope scope = closed.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.All(
            await db.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item =>
            {
                Assert.Equal(SyncOperationStatus.Pending, item.Status);
                Assert.Null(item.ClaimedPayload);
            });

        client.Dispose();
    }

    [Fact]
    public async Task ClosedDispatchGate_DoesNotBlockCoreToMobilePush()
    {
        await using var closed = new SqliteAuthWebApplicationFactory(clinicalApplyEnabled: false);
        HttpClient client = closed.CreateClientAndInitializeSqlite();
        Guid customerId = Guid.NewGuid();
        var (response, _) = await CorePushHttp.PostPushAsync(
            client,
            CorePushHttp.PushRequest(
                customerId,
                Guid.NewGuid(),
                """{ "titles": { "created": [{ "core_id": "title-1", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "name_en": "Dr" }] } }"""));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        client.Dispose();
    }

    [Fact]
    public async Task SessionExpirationAfterAcceptance_LeavesPendingWorkWhenGateIsClosed()
    {
        await using var closed = new SqliteAuthWebApplicationFactory(clinicalApplyEnabled: false);
        HttpClient client = closed.CreateClientAndInitializeSqlite();
        AuthTestUser user = AuthTestSeed.SeedProvider(closed.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(closed, user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(client, user.CustomerId, patientId, "create", access, session, "Expire")).Response.StatusCode);

        using (IServiceScope scope = closed.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            db.OperatorSessions.RemoveRange(db.OperatorSessions.Where(item => item.CustomerId == user.CustomerId));
            await db.SaveChangesAsync();
        }

        closed.Clock.Advance(TimeSpan.FromDays(7).Add(TimeSpan.FromSeconds(1)));
        var pull = await CorePushHttp.PostPullAsync(
            client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Assert.Equal(0, CorePushHttp.Data(pull.Body).GetProperty("createdCount").GetInt32());

        using IServiceScope verify = closed.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> rows = await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, item => Assert.Equal(SyncOperationStatus.Pending, item.Status));
        client.Dispose();
    }

    [Fact]
    public async Task TenantIsolation_RejectsForeignBatchAcknowledgement()
    {
        AuthTestUser clinicA = AuthTestSeed.SeedProvider(_factory.Services);
        AuthTestUser clinicB = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(clinicA);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(clinicA.CustomerId, patientId, "create", access, session, "Tenant")).Response.StatusCode);

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{clinicA.CustomerId}}", "tables": ["persons", "patients"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Guid personId;
        string personOperationId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            personId = (await db.Patients.SingleAsync(item => item.Id == patientId)).PersonId;
            personOperationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());
        }

        var ack = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{clinicB.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "stolen" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, ack.Response.StatusCode);
        Assert.Contains("ACK_BATCH_NOT_FOUND", CorePushHttp.ErrorCodes(ack.Body));

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.All(
            await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == clinicA.CustomerId).ToListAsync(),
            item => Assert.Equal(SyncOperationStatus.Processing, item.Status));
    }

    [Fact]
    public async Task SuccessfulCreateAck_StoresLiveCoreIdAndClearsFrozenPayload()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "CreateId")).Response.StatusCode);

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        JsonElement createdPatient = CorePushHttp.Data(pull.Body)
            .GetProperty("changes").GetProperty("patients").GetProperty("created")[0];
        Assert.True(
            !createdPatient.TryGetProperty("core_id", out JsonElement frozenCoreId) ||
            frozenCoreId.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ||
            string.IsNullOrWhiteSpace(frozenCoreId.GetString()));

        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Guid personId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            personId = (await db.Patients.SingleAsync(item => item.Id == patientId)).PersonId;
        }

        string personOperationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());
        string patientOperationId = CorePushHttp.PullOperationId(pull.Body, "patients", patientId.ToString());
        var ack = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person" },
                { "operation_id": "{{patientOperationId}}", "table": "patients", "mobile_id": "{{patientId}}", "core_id": "core-patient" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.OK, ack.Response.StatusCode);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Patient patient = await verifyDb.Patients.SingleAsync(item => item.Id == patientId);
        Assert.Equal("core-patient", patient.CoreId);
        Assert.All(
            await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item =>
            {
                Assert.Equal(SyncOperationStatus.Completed, item.Status);
                Assert.Null(item.ClaimedPayload);
            });
    }

    [Fact]
    public async Task AmbiguousAcknowledgement_IsRejectedWithoutCompletingTheBatch()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Ambiguous")).Response.StatusCode);

        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Guid personId;
        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            personId = (await db.Patients.SingleAsync(item => item.Id == patientId)).PersonId;
        }

        string personOperationId = CorePushHttp.PullOperationId(pull.Body, "persons", personId.ToString());
        var ack = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{user.CustomerId}}",
              "batch_id": "{{batchId}}",
              "created": [
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person" },
                { "operation_id": "{{personOperationId}}", "table": "persons", "mobile_id": "{{personId}}", "core_id": "core-person-2" }
              ]
            }
            """);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, ack.Response.StatusCode);
        Assert.Contains("ACK_OPERATION_AMBIGUOUS", CorePushHttp.ErrorCodes(ack.Body));

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.All(
            await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item => Assert.Equal(SyncOperationStatus.Processing, item.Status));
    }

    [Fact]
    public async Task DifferentOperatorCoreId_IsNotMerged()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "CoreAuthor")).Response.StatusCode);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            foreach (MobileSyncOutbox row in await db.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync())
                row.OperatorCoreId = "op-previous-core";
            await db.SaveChangesAsync();
        }

        long timestamp = await PullTimestamp(user.CustomerId, access, session);
        var (response, body) = await PushPatient(user.CustomerId, patientId, "update", access, session, "LaterCore", timestamp);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("MOBILE_SYNC_PENDING_AUTHOR_CONFLICT", CorePushHttp.ErrorCodes(body));

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Patient patient = await verifyDb.Patients.Include(item => item.Person).SingleAsync(item => item.Id == patientId);
        Assert.Equal("Coreauthor", patient.Person.FirstName);
        Assert.All(
            await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync(),
            item => Assert.Equal("op-previous-core", item.OperatorCoreId));
    }

    [Fact]
    public async Task ConcurrentSameOperatorUpdates_KeepASinglePendingOwner()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Start")).Response.StatusCode);
        long timestamp = await PullTimestamp(user.CustomerId, access, session);

        Task<(HttpResponseMessage Response, JsonDocument Body)> firstUpdate =
            PushPatient(user.CustomerId, patientId, "update", access, session, "First", timestamp);
        Task<(HttpResponseMessage Response, JsonDocument Body)> secondUpdate =
            PushPatient(user.CustomerId, patientId, "update", access, session, "Second", timestamp);
        await Task.WhenAll(firstUpdate, secondUpdate);

        HttpStatusCode[] statuses = [(await firstUpdate).Response.StatusCode, (await secondUpdate).Response.StatusCode];
        Assert.Contains(HttpStatusCode.OK, statuses);
        Assert.All(statuses, status => Assert.True(status is HttpStatusCode.OK or HttpStatusCode.Conflict));

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> pendingPatients = await db.MobileSyncOutbox
            .Where(item =>
                item.CustomerId == user.CustomerId &&
                item.EntityType == SyncEntityType.Patient &&
                item.EntityId == patientId.ToString() &&
                item.Status == SyncOperationStatus.Pending)
            .ToListAsync();
        Assert.Single(pendingPatients);
        Assert.Equal(user.OperatorId, pendingPatients[0].OperatorId);
        Patient patient = await db.Patients.Include(item => item.Person).SingleAsync(item => item.Id == patientId);
        Assert.Contains(patient.Person.FirstName, new[] { "Start", "First", "Second" });
    }

    [Fact]
    public async Task ClaimVersusSameOperatorUpdate_DoesNotRewriteAClaimedPayload()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "Original")).Response.StatusCode);
        long timestamp = await PullTimestamp(user.CustomerId, access, session);

        Task<(HttpResponseMessage Response, JsonDocument Body)> pullTask =
            CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Task<(HttpResponseMessage Response, JsonDocument Body)> updateTask =
            PushPatient(user.CustomerId, patientId, "update", access, session, "Later", timestamp);
        await Task.WhenAll(pullTask, updateTask);

        var pull = await pullTask;
        var update = await updateTask;
        Assert.Equal(HttpStatusCode.OK, pull.Response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, update.Response.StatusCode);

        string claimedName = CorePushHttp.Data(pull.Body)
            .GetProperty("changes").GetProperty("persons").GetProperty("created")[0]
            .GetProperty("first_name").GetString()!;
        Assert.Contains(claimedName, new[] { "Original", "Later" });

        var retry = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Assert.Equal(
            CorePushHttp.Data(pull.Body).GetProperty("changes").GetRawText(),
            CorePushHttp.Data(retry.Body).GetProperty("changes").GetRawText());

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(1, await db.MobileSyncOutbox.CountAsync(item =>
            item.CustomerId == user.CustomerId &&
            item.EntityType == SyncEntityType.Person &&
            item.Status == SyncOperationStatus.Processing));
        Assert.True(await db.MobileSyncOutbox.CountAsync(item =>
            item.CustomerId == user.CustomerId &&
            item.EntityType == SyncEntityType.Person &&
            (item.Status == SyncOperationStatus.Pending || item.Status == SyncOperationStatus.Processing)) <= 2);
    }

    [Fact]
    public async Task SessionExpirationAfterAcceptance_LeavesPendingWorkClaimableWhenGateIsOpen()
    {
        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        Guid patientId = Guid.NewGuid();
        (string access, string session) = Issue(user);
        Assert.Equal(HttpStatusCode.OK, (await PushPatient(user.CustomerId, patientId, "create", access, session, "ExpireOpen")).Response.StatusCode);

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            db.OperatorSessions.RemoveRange(db.OperatorSessions.Where(item => item.CustomerId == user.CustomerId));
            await db.SaveChangesAsync();
        }

        _factory.Clock.Advance(TimeSpan.FromDays(7).Add(TimeSpan.FromSeconds(1)));
        var pull = await CorePushHttp.PostPullAsync(
            _client,
            $$"""{ "customer_id": "{{user.CustomerId}}", "tables": ["persons", "patients"] }""");
        Assert.Equal(HttpStatusCode.OK, pull.Response.StatusCode);
        Assert.True(CorePushHttp.Data(pull.Body).GetProperty("createdCount").GetInt32() > 0);

        using IServiceScope verify = _factory.Services.CreateScope();
        ClinicDbContext verifyDb = verify.ServiceProvider.GetRequiredService<ClinicDbContext>();
        List<MobileSyncOutbox> rows = await verifyDb.MobileSyncOutbox.Where(item => item.CustomerId == user.CustomerId).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, item =>
        {
            Assert.Equal(SyncOperationStatus.Processing, item.Status);
            Assert.False(string.IsNullOrWhiteSpace(item.ClaimedPayload));
            Assert.Equal(user.OperatorId, item.OperatorId);
        });
    }

    private MobileSyncOutbox PendingRow(AuthTestUser user, Guid entityId, string operatorCoreId) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerId = user.CustomerId,
            EntityType = SyncEntityType.Patient,
            EntityId = entityId.ToString(),
            Operation = SyncEntityOperation.Created,
            Status = SyncOperationStatus.Pending,
            CreatedAt = _factory.Clock.GetUtcNow(),
            OperatorId = user.OperatorId,
            OperatorCoreId = operatorCoreId,
            OperatorSessionId = Guid.NewGuid()
        };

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
        Issue(_factory, user.CustomerId, user.ProviderId, user.OperatorId);

    private (string Access, string Session) Issue(Guid customerId, string providerId, Guid operatorId) =>
        Issue(_factory, customerId, providerId, operatorId);

    private static (string Access, string Session) Issue(
        SqliteAuthWebApplicationFactory factory,
        AuthTestUser user) =>
        Issue(factory, user.CustomerId, user.ProviderId, user.OperatorId);

    private static (string Access, string Session) Issue(
        SqliteAuthWebApplicationFactory factory,
        Guid customerId,
        string providerId,
        Guid operatorId)
    {
        Guid deviceId = Guid.NewGuid();
        DeviceSessionTokens deviceSession = AuthTestSeed.IssueDeviceSessionAsync(
            factory.Services,
            customerId,
            deviceId).GetAwaiter().GetResult();

        using IServiceScope scope = factory.Services.CreateScope();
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

    private Task<(HttpResponseMessage Response, JsonDocument Body)> PushPatient(
        Guid customerId,
        Guid patientId,
        string operation,
        string access,
        string session,
        string firstName,
        long lastPulledAt = 0) =>
        PushPatient(_client, customerId, patientId, operation, access, session, firstName, lastPulledAt);

    private static async Task<(HttpResponseMessage Response, JsonDocument Body)> PushPatient(
        HttpClient client,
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
            client,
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
}
