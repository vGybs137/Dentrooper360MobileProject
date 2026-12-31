using Clinic.Contracts.Sync.Core.Pull;
using System.Diagnostics;
using System.Net;
using System.Text;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Common.Services;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Pull.Validation;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Performance;

[Trait("Category", "Performance")]
public sealed class CorePullAckPerformanceTests : IClassFixture<CorePushWebApplicationFactory>
{
    private static readonly TimeSpan PullBudget = TimeSpan.FromSeconds(15);

    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CorePullAckPerformanceTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
        _client.Timeout = TimeSpan.FromSeconds(30);
    }

    [Fact]
    public async Task Pull_RespectsLimit_AndLeavesRemainderPending()
    {
        Guid customerId = Guid.NewGuid();
        CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, 400);

        var (_, body) = await CorePushHttp.PostPullAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "tables": ["persons"],
              "limit": 100
            }
            """);

        Assert.Equal(100, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(100, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Processing));
        Assert.Equal(300, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Pending));
    }

    [Fact]
    public async Task Pull_DefaultLimit_CapsAt250()
    {
        Guid customerId = Guid.NewGuid();
        CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, 400);

        var (_, body) = await CorePushHttp.PostPullAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "tables": ["persons"]
            }
            """);

        Assert.Equal(CorePullRequestPayloadValidator.DefaultLimit, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
    }

    [Fact]
    public async Task Pull_MaxBatch_CompletesWithinBudget()
    {
        Guid customerId = Guid.NewGuid();
        CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, CorePullRequestPayloadValidator.MaxLimit);

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostPullAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "tables": ["persons"],
              "limit": {{CorePullRequestPayloadValidator.MaxLimit}}
            }
            """);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(CorePullRequestPayloadValidator.MaxLimit, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
        Assert.True(
            stopwatch.Elapsed < PullBudget,
            $"Pull of {CorePullRequestPayloadValidator.MaxLimit} rows took {stopwatch.Elapsed.TotalSeconds:F2}s (budget {PullBudget.TotalSeconds}s).");
    }

    [Fact]
    public async Task Pull_LimitAboveMax_FailsFast()
    {
        Guid customerId = Guid.NewGuid();
        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostPullAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "tables": ["persons"],
              "limit": 1001
            }
            """);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PULL_LIMIT_INVALID", CorePushHttp.ErrorCodes(body));
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Pull_DroppedConnection_RetryReturnsSameBatch()
    {
        Guid customerId = Guid.NewGuid();
        CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, 50);

        var first = await CorePushHttp.PostPullAsync(_client, $$"""
            { "customer_id": "{{customerId}}", "tables": ["persons"] }
            """);
        Guid batchId = CorePushHttp.Data(first.Body).GetProperty("batchId").GetGuid();

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await CorePushHttp.PostPullAsync(
                _client,
                $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"] }""",
                cts.Token));

        var retry = await CorePushHttp.PostPullAsync(_client, $$"""
            { "customer_id": "{{customerId}}", "tables": ["persons"] }
            """);

        Assert.Equal(batchId, CorePushHttp.Data(retry.Body).GetProperty("batchId").GetGuid());
        Assert.Equal(50, CorePushHttp.Data(retry.Body).GetProperty("createdCount").GetInt32());
    }

    [Fact]
    public async Task Pull_CancelledToken_DoesNotHang()
    {
        Guid customerId = Guid.NewGuid();
        CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, 20);

        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ICoreSyncService>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var stopwatch = Stopwatch.StartNew();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.PullAsync(
                new CorePullRequestPayload
                {
                    CustomerId = customerId.ToString(),
                    Tables = ["persons"]
                },
                [],
                cts.Token));
        stopwatch.Stop();

        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task ConcurrentPulls_DoNotCreateMoreProcessingRowsThanPending()
    {
        Guid customerId = Guid.NewGuid();
        const int pending = 200;
        CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, pending);

        Task<(HttpResponseMessage Response, System.Text.Json.JsonDocument Body)>[] pulls =
        [
            CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"], "limit": 100 }"""),
            CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"], "limit": 100 }"""),
            CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"], "limit": 100 }"""),
            CorePushHttp.PostPullAsync(_client, $$"""{ "customer_id": "{{customerId}}", "tables": ["persons"], "limit": 100 }""")
        ];

        await Task.WhenAll(pulls);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        int processing = db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Processing);
        int stillPending = db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Pending);

        Assert.Equal(pending, processing + stillPending);
        Assert.True(processing <= pending);
        Assert.All(db.MobileSyncOutbox.Where(item => item.CustomerId == customerId), item =>
            Assert.True(item.BatchId is null || item.Status == SyncOperationStatus.Processing));
    }

    [Fact]
    public async Task Ack_LargeCreatedBatch_CompletesWithinBudget()
    {
        Guid customerId = Guid.NewGuid();
        const int size = 250;
        List<Guid> ids = CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, size);

        var pull = await CorePushHttp.PostPullAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "tables": ["persons"],
              "limit": {{size}}
            }
            """);
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Dictionary<string, string> operationIds = CorePushHttp.PullOperationIds(pull.Body, "persons");

        var createdJson = new StringBuilder();
        createdJson.Append('[');
        for (int index = 0; index < ids.Count; index++)
        {
            if (index > 0)
                createdJson.Append(',');
            createdJson.Append($$"""{"operation_id":"{{operationIds[ids[index].ToString()]}}","table":"persons","mobile_id":"{{ids[index]}}","core_id":"core-{{index}}"}""");
        }
        createdJson.Append(']');

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{batchId}}",
              "created": {{createdJson}}
            }
            """);
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(size, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
        Assert.Equal(size, CorePushHttp.Data(body).GetProperty("ackedCount").GetInt32());
        Assert.True(
            stopwatch.Elapsed < TimeSpan.FromSeconds(8),
            $"Ack of {size} rows took {stopwatch.Elapsed.TotalSeconds:F2}s (budget 8s).");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(0, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Processing));
        Assert.Equal(size, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Completed));
    }

    [Fact]
    public async Task Ack_DuplicateAfterSuccess_IsRejectedWithoutRework()
    {
        Guid customerId = Guid.NewGuid();
        List<Guid> ids = CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, 25);

        var pull = await CorePushHttp.PostPullAsync(_client, $$"""
            { "customer_id": "{{customerId}}", "tables": ["persons"] }
            """);
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Dictionary<string, string> operationIds = CorePushHttp.PullOperationIds(pull.Body, "persons");

        string created = string.Join(',', ids.Select((id, index) =>
            $$"""{"operation_id":"{{operationIds[id.ToString()]}}","table":"persons","mobile_id":"{{id}}","core_id":"core-{{index}}"}"""));

        var first = await CorePushHttp.PostAckAsync(_client, $$"""
            { "customer_id": "{{customerId}}", "batch_id": "{{batchId}}", "created": [{{created}}] }
            """);
        Assert.Equal(HttpStatusCode.OK, first.Response.StatusCode);

        var duplicate = await CorePushHttp.PostAckAsync(_client, $$"""
            { "customer_id": "{{customerId}}", "batch_id": "{{batchId}}", "created": [{{created}}] }
            """);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicate.Response.StatusCode);
        Assert.Contains("ACK_BATCH_NOT_FOUND", CorePushHttp.ErrorCodes(duplicate.Body));
    }

    [Fact]
    public async Task Ack_LargeMixedOutcomeBatch_StaysConsistent()
    {
        Guid customerId = Guid.NewGuid();
        List<Guid> ids = CorePullAckSeed.SeedPendingPersons(_factory.Services, customerId, 90);

        var pull = await CorePushHttp.PostPullAsync(_client, $$"""
            { "customer_id": "{{customerId}}", "tables": ["persons"], "limit": 90 }
            """);
        Guid batchId = CorePushHttp.Data(pull.Body).GetProperty("batchId").GetGuid();
        Dictionary<string, string> operationIds = CorePushHttp.PullOperationIds(pull.Body, "persons");

        var created = ids.Take(60).Select((id, index) =>
            $$"""{"operation_id":"{{operationIds[id.ToString()]}}","table":"persons","mobile_id":"{{id}}","core_id":"core-{{index}}"}""");
        var errors = ids.Skip(60).Take(15).Select(id =>
            $$"""{"operation_id":"{{operationIds[id.ToString()]}}","table":"persons","mobile_id":"{{id}}","code":"CORE_REJECTED","message":"bad"}""");
        var conflicts = ids.Skip(75).Select(id =>
            $$"""{"operation_id":"{{operationIds[id.ToString()]}}","table":"persons","mobile_id":"{{id}}","code":"CONFLICT","message":"core wins"}""");

        var (response, body) = await CorePushHttp.PostAckAsync(_client, $$"""
            {
              "customer_id": "{{customerId}}",
              "batch_id": "{{batchId}}",
              "created": [{{string.Join(',', created)}}],
              "errors": [{{string.Join(',', errors)}}],
              "conflicts": [{{string.Join(',', conflicts)}}]
            }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(60, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
        Assert.Equal(15, CorePushHttp.Data(body).GetProperty("errorCount").GetInt32());
        Assert.Equal(15, CorePushHttp.Data(body).GetProperty("conflictCount").GetInt32());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(0, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Processing));
        Assert.Equal(60, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Completed));
        Assert.Equal(15, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Error));
        Assert.Equal(15, db.MobileSyncOutbox.Count(item =>
            item.CustomerId == customerId && item.Status == SyncOperationStatus.Conflict));
    }
}
