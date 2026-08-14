using System.Diagnostics;
using System.Net;
using System.Text;
using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Services;
using Clinic.Sync.Core.Push.Records;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Performance;

[Trait("Category", "Performance")]
public sealed class CorePushPerformanceTests : IClassFixture<CorePushWebApplicationFactory>
{
    private static readonly TimeSpan PushBudget = TimeSpan.FromSeconds(15);
    private const string Audit = """ "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" """;

    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CorePushPerformanceTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
        _client.Timeout = TimeSpan.FromSeconds(30);
    }

    [Fact]
    public async Task Push_FlushSizedTitleBatch_CompletesWithinBudget()
    {
        await AssertTitleBatchCompletesAsync(count: 250, expectedCreated: 250);
    }

    [Fact]
    public async Task Push_TwoFlushTitleBatch_CompletesWithinBudget()
    {
        await AssertTitleBatchCompletesAsync(count: 500, expectedCreated: 500);
    }

    [Fact]
    public async Task Push_IdempotentRetry_DoesNotDuplicateRows()
    {
        Guid customerId = Guid.NewGuid();
        Guid batchId = Guid.NewGuid();
        string[] coreIds = [.. Enumerable.Range(0, 80).Select(index => $"t-{index:D4}")];
        string changes = TitleCreatedChanges(coreIds);

        var first = await CorePushHttp.PostPushAsync(_client, CorePushHttp.PushRequest(customerId, batchId, changes));
        Assert.Equal(HttpStatusCode.OK, first.Response.StatusCode);
        Assert.Equal(80, CorePushHttp.Data(first.Body).GetProperty("createdCount").GetInt32());

        var retry = await CorePushHttp.PostPushAsync(_client, CorePushHttp.PushRequest(customerId, Guid.NewGuid(), changes));
        Assert.Equal(HttpStatusCode.OK, retry.Response.StatusCode);
        Assert.Equal(80, CorePushHttp.Data(retry.Body).GetProperty("updatedCount").GetInt32());
        Assert.Equal(80, CorePushHttp.WarningCodes(retry.Body).Count(code => code == "UPDATE_RECORD_ALREADY_EXISTS"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(80, db.Titles.Count(item => item.CustomerId == customerId));
    }

    [Fact]
    public async Task Push_DroppedConnection_RetryStillAppliesOnce()
    {
        Guid customerId = Guid.NewGuid();
        string changes = TitleCreatedChanges(["net-1", "net-2", "net-3"]);

        var first = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), changes));
        Assert.Equal(3, CorePushHttp.Data(first.Body).GetProperty("createdCount").GetInt32());

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await CorePushHttp.PostPushAsync(
                _client,
                CorePushHttp.PushRequest(customerId, Guid.NewGuid(), changes),
                cts.Token));

        var retry = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), changes));
        Assert.Equal(HttpStatusCode.OK, retry.Response.StatusCode);
        Assert.Equal(3, CorePushHttp.Data(retry.Body).GetProperty("updatedCount").GetInt32());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(3, db.Titles.Count(item => item.CustomerId == customerId));
    }

    [Fact]
    public async Task Push_CancelledToken_DoesNotHang()
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ICoreSyncService>();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var stopwatch = Stopwatch.StartNew();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.PushAsync(
                new CorePushRequestPayload
                {
                    CustomerId = Guid.NewGuid().ToString(),
                    BatchId = Guid.NewGuid().ToString(),
                    Changes = []
                },
                [],
                cts.Token));
        stopwatch.Stop();

        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Push_InvalidEnvelope_FailsFast()
    {
        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostPushAsync(_client, """{ "changes": { "titles": { "created": [] } } }""");
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PUSH_CUSTOMER_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Push_ConcurrentDistinctBatches_AllPersist()
    {
        Guid customerId = Guid.NewGuid();

        Task<(HttpResponseMessage Response, System.Text.Json.JsonDocument Body)>[] pushes =
        [
            PushTitlesAsync(customerId, 0, 25),
            PushTitlesAsync(customerId, 25, 25),
            PushTitlesAsync(customerId, 50, 25),
            PushTitlesAsync(customerId, 75, 25)
        ];

        await Task.WhenAll(pushes);

        Assert.All(pushes, push =>
        {
            Assert.Equal(HttpStatusCode.OK, push.Result.Response.StatusCode);
            Assert.Equal(25, CorePushHttp.Data(push.Result.Body).GetProperty("createdCount").GetInt32());
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(100, db.Titles.Count(item => item.CustomerId == customerId));
    }

    [Fact]
    public async Task Push_MixedCreateUpdateDelete_StaysConsistent()
    {
        Guid customerId = Guid.NewGuid();
        string[] coreIds = [.. Enumerable.Range(0, 120).Select(index => $"mix-{index:D3}")];

        var created = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), TitleCreatedChanges(coreIds)));
        Assert.Equal(120, CorePushHttp.Data(created.Body).GetProperty("createdCount").GetInt32());

        var mixedJson = $$"""
            {
              "titles": {
                "updated": [{{string.Join(',', coreIds.Take(40).Select(TitleRow))}}],
                "deleted": [{{string.Join(',', coreIds.Skip(40).Take(40).Select(TitleDeleteRow))}}]
              }
            }
            """;

        var mixed = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), mixedJson));

        Assert.Equal(HttpStatusCode.OK, mixed.Response.StatusCode);
        Assert.Equal(40, CorePushHttp.Data(mixed.Body).GetProperty("updatedCount").GetInt32());
        Assert.Equal(40, CorePushHttp.Data(mixed.Body).GetProperty("deletedCount").GetInt32());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(120, db.Titles.Count(item => item.CustomerId == customerId));
        Assert.Equal(40, db.Titles.Count(item => item.CustomerId == customerId && item.DeletedAt != null));
    }

    [Fact]
    public async Task Push_PersonBatch_CompletesWithinBudget()
    {
        Guid customerId = Guid.NewGuid();
        const int count = 200;
        var rows = new StringBuilder();
        rows.Append('[');
        for (int index = 0; index < count; index++)
        {
            if (index > 0)
                rows.Append(',');
            Guid mobileId = Guid.NewGuid();
            rows.Append($$"""{"mobile_id":"{{mobileId}}","core_id":"p-{{index}}",{{Audit}},"first_name":"Perf{{index}}"}""");
        }
        rows.Append(']');

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), $$"""{ "persons": { "created": {{rows}} } }"""));
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(count, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
        Assert.True(
            stopwatch.Elapsed < PushBudget,
            $"Push of {count} persons took {stopwatch.Elapsed.TotalSeconds:F2}s (budget {PushBudget.TotalSeconds}s).");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(count, db.Persons.Count(item => item.CustomerId == customerId));
    }

    private async Task AssertTitleBatchCompletesAsync(int count, int expectedCreated)
    {
        Guid customerId = Guid.NewGuid();
        string[] coreIds = [.. Enumerable.Range(0, count).Select(index => $"perf-{index:D4}")];

        var stopwatch = Stopwatch.StartNew();
        var (response, body) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), TitleCreatedChanges(coreIds)));
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedCreated, CorePushHttp.Data(body).GetProperty("createdCount").GetInt32());
        Assert.True(
            stopwatch.Elapsed < PushBudget,
            $"Push of {count} titles took {stopwatch.Elapsed.TotalSeconds:F2}s (budget {PushBudget.TotalSeconds}s).");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal(count, db.Titles.Count(item => item.CustomerId == customerId));
        Assert.All(
            db.Titles.Where(item => item.CustomerId == customerId),
            title => Assert.Equal(CoreSyncIdHelper.BuildId(customerId, title.CoreId!), title.Id));
    }

    private Task<(HttpResponseMessage Response, System.Text.Json.JsonDocument Body)> PushTitlesAsync(
        Guid customerId,
        int start,
        int count)
    {
        string[] coreIds = [.. Enumerable.Range(start, count).Select(index => $"c-{index:D4}")];
        return CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), TitleCreatedChanges(coreIds)));
    }

    private static string TitleCreatedChanges(IReadOnlyList<string> coreIds) =>
        $$"""{ "titles": { "created": [{{string.Join(',', coreIds.Select(TitleRow))}}] } }""";

    private static string TitleRow(string coreId) =>
        $$"""{"core_id":"{{coreId}}",{{Audit}},"name_en":"Title {{coreId}}"}""";

    private static string TitleDeleteRow(string coreId) =>
        $$"""{"core_id":"{{coreId}}",{{Audit}}}""";
}
