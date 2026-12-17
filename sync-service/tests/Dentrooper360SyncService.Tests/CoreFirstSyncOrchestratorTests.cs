using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CoreFirstSyncOrchestratorTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");
    private static readonly TenantRegistration Registration = new(
        CustomerId.ToString("D"),
        "branch",
        Enabled: true,
        @"C:\tenants\test",
        "sql",
        "db",
        "login",
        "https://clinic.example");

    [Fact]
    public async Task HandleAsync_when_completed_skips_handlers_and_api()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Completed);
        var handler = new FakeFirstSyncHandler(SyncTableNames.Persons);
        var orchestrator = CreateOrchestrator(api, store, handler);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(result.HasChanges);
        Assert.Equal(0, result.PostedCount);
        Assert.Equal(0, handler.ReadCount);
        Assert.Equal(0, api.FirstSyncCount);
        Assert.Equal(CoreFirstSyncStatus.Completed, store.State.Status);
    }

    [Fact]
    public async Task HandleAsync_when_pending_posts_flat_changes_until_empty_and_marks_completed()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        var fullPage = Enumerable.Range(1, SyncTableNames.CoreFirstSyncLimit)
            .Select(i => Row($$"""{"core_id":"{{i}}"}"""))
            .ToArray();
        var handler = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages =
            [
                fullPage,
                [],
            ],
        };
        var orchestrator = CreateOrchestrator(api, store, handler);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.True(result.HasChanges);
        Assert.Equal(SyncTableNames.CoreFirstSyncLimit, result.PostedCount);
        Assert.Equal(2, handler.ReadCount);
        Assert.Equal(1, api.FirstSyncCount);
        Assert.Equal(CoreFirstSyncStatus.Completed, store.State.Status);
        Assert.Null(store.State.LastError);
        Assert.Null(store.State.LastTable);
        Assert.Null(store.State.LastOffset);

        var request = Assert.Single(api.Requests);
        Assert.Equal(CustomerId.ToString("D"), request.CustomerId);
        Assert.False(string.IsNullOrWhiteSpace(request.BatchId));
        Assert.NotNull(request.Changes);
        var rows = Assert.Single(request.Changes!);
        Assert.Equal(SyncTableNames.Persons, rows.Key);
        Assert.Equal(SyncTableNames.CoreFirstSyncLimit, rows.Value.Count);
        Assert.Equal("1", rows.Value[0].GetProperty("core_id").GetString());
        Assert.Equal(
            SyncTableNames.CoreFirstSyncLimit.ToString(),
            rows.Value[^1].GetProperty("core_id").GetString());
    }

    [Fact]
    public async Task HandleAsync_when_api_fails_marks_failed_and_returns_succeeded_false()
    {
        var api = new FakeClinicApi
        {
            FirstSyncResult = new ClinicHttpResult<CoreFirstSyncResponse>(
                false,
                500,
                null,
                "Clinic API returned 500."),
        };
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        var handler = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages =
            [
                [Row("""{"core_id":"1"}""")],
            ],
        };
        var orchestrator = CreateOrchestrator(api, store, handler);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(0, result.PostedCount);
        Assert.Contains("500", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Equal(1, api.FirstSyncCount);
        Assert.Equal(CoreFirstSyncStatus.Failed, store.State.Status);
        Assert.Equal(SyncTableNames.Persons, store.State.LastTable);
        Assert.Null(store.State.LastKey);
        Assert.Null(store.State.LastOffset);
        Assert.Contains("500", store.State.LastError, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_packs_a_short_page_with_the_next_table()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [[Row("""{"core_id":"person-1"}""")]],
        };
        var providers = new FakeFirstSyncHandler(SyncTableNames.Providers)
        {
            Pages = [[Row("""{"core_id":"provider-1"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, persons, providers);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.PostedCount);
        var request = Assert.Single(api.Requests);
        Assert.Equal(
            [SyncTableNames.Persons, SyncTableNames.Providers],
            request.Changes!.Keys.ToArray());
        Assert.Equal(1, providers.ReadCount);
    }

    [Fact]
    public async Task HandleAsync_does_not_start_the_next_table_while_the_current_page_is_full()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        JsonElement[] fullPage = [.. Enumerable.Range(1, SyncTableNames.CoreFirstSyncLimit).Select(i => Row($$"""{"core_id":"{{i}}"}"""))];
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [fullPage, fullPage],
        };
        var providers = new FakeFirstSyncHandler(SyncTableNames.Providers)
        {
            Pages = [[Row("""{"core_id":"provider-1"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, persons, providers);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(SyncTableNames.CoreFirstSyncRowBudget + 1, result.PostedCount);
        Assert.Equal(2, api.FirstSyncCount);
        Assert.Equal([SyncTableNames.Persons], api.Requests[0].Changes!.Keys.ToArray());
        Assert.Equal(SyncTableNames.CoreFirstSyncRowBudget, api.Requests[0].Changes![SyncTableNames.Persons].Count);
        Assert.Equal([SyncTableNames.Providers], api.Requests[1].Changes!.Keys.ToArray());
    }

    [Fact]
    public async Task HandleAsync_does_not_pack_across_a_table_with_no_handler()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [[Row("""{"core_id":"person-1"}""")]],
        };
        var patients = new FakeFirstSyncHandler(SyncTableNames.Patients)
        {
            Pages = [[Row("""{"core_id":"patient-1"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, persons, patients);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(2, api.FirstSyncCount);
        Assert.Equal([SyncTableNames.Persons], api.Requests[0].Changes!.Keys.ToArray());
        Assert.Equal([SyncTableNames.Patients], api.Requests[1].Changes!.Keys.ToArray());
    }

    [Fact]
    public async Task HandleAsync_refreshes_service_statuses_before_resuming_persons()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Failed);
        store.State.LastTable = SyncTableNames.Persons;
        store.State.LastKey = "100";
        var statuses = new FakeFirstSyncHandler(SyncTableNames.ServiceStatuses)
        {
            Pages = [[Row("""{"core_id":"4","name_en":"Completed"}""")]],
        };
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [[Row("""{"core_id":"101"}""")]],
        };
        var services = new FakeFirstSyncHandler(SyncTableNames.Services)
        {
            Pages = [[Row("""{"core_id":"1","status_id":"4"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, statuses, persons, services);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal([null], statuses.AfterKeys);
        Assert.Equal(["100"], persons.AfterKeys);
        Assert.Equal(SyncTableNames.ServiceStatuses, api.Requests[0].Changes!.Keys.Single());
        Assert.Equal("4", api.Requests[0].Changes![SyncTableNames.ServiceStatuses][0].GetProperty("core_id").GetString());
        Assert.DoesNotContain(api.Requests[0].Changes!.Keys, key => key == SyncTableNames.Services);
        Assert.Contains(api.Requests.Skip(1), request => request.Changes!.ContainsKey(SyncTableNames.Services));
        Assert.Equal(CoreFirstSyncStatus.Completed, store.State.Status);
    }

    [Fact]
    public async Task HandleAsync_resumes_at_the_checkpoint_and_skips_earlier_tables()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Failed);
        store.State.LastTable = SyncTableNames.Providers;
        store.State.LastKey = "40";
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [[Row("""{"core_id":"person-1"}""")]],
        };
        var providers = new FakeFirstSyncHandler(SyncTableNames.Providers)
        {
            Pages = [[Row("""{"core_id":"provider-1"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, persons, providers);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(0, persons.ReadCount);
        Assert.Equal(["40"], providers.AfterKeys);
        Assert.Equal([SyncTableNames.Providers], Assert.Single(api.Requests).Changes!.Keys.ToArray());
    }

    [Fact]
    public async Task HandleAsync_after_a_failed_page_continues_at_that_offset()
    {
        var api = new FakeClinicApi();
        api.ScriptedResults.Enqueue(new ClinicHttpResult<CoreFirstSyncResponse>(true, 200, new CoreFirstSyncResponse(), null));
        api.ScriptedResults.Enqueue(new ClinicHttpResult<CoreFirstSyncResponse>(false, 500, null, "Clinic API returned 500."));
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        JsonElement[] firstPage = [.. Enumerable.Range(1, SyncTableNames.CoreFirstSyncLimit).Select(i => Row($$"""{"core_id":"{{i}}"}"""))];
        JsonElement[] secondPage = [.. Enumerable.Range(SyncTableNames.CoreFirstSyncLimit + 1, SyncTableNames.CoreFirstSyncLimit).Select(i => Row($$"""{"core_id":"{{i}}"}"""))];
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [firstPage, secondPage, [Row("""{"core_id":"tail"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, persons);

        var failed = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.False(failed.Succeeded);
        Assert.Equal(SyncTableNames.CoreFirstSyncRowBudget, failed.PostedCount);
        Assert.Equal(SyncTableNames.Persons, store.State.LastTable);
        Assert.Equal(SyncTableNames.CoreFirstSyncRowBudget.ToString(), store.State.LastKey);
        Assert.Equal(
            [null, SyncTableNames.CoreFirstSyncLimit.ToString(), SyncTableNames.CoreFirstSyncRowBudget.ToString()],
            persons.AfterKeys);

        var resumedPersons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [[Row("""{"core_id":"tail"}""")]],
        };
        var resumedApi = new FakeClinicApi();
        var resumed = CreateOrchestrator(resumedApi, store, resumedPersons);

        var result = await resumed.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal([SyncTableNames.CoreFirstSyncRowBudget.ToString()], resumedPersons.AfterKeys);
    }

    [Fact]
    public async Task HandleAsync_pages_fifty_thousand_persons_in_thousand_row_reads()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        const int total = 50_000;
        var pages = new List<IReadOnlyList<JsonElement>>();
        for (int start = 1; start <= total; start += SyncTableNames.CoreFirstSyncLimit)
        {
            pages.Add(Enumerable.Range(start, SyncTableNames.CoreFirstSyncLimit)
                .Select(id => Row($$"""{"core_id":"{{id}}"}"""))
                .ToArray());
        }

        pages.Add([]);
        var handler = new FakeFirstSyncHandler(SyncTableNames.Persons) { Pages = pages };
        var orchestrator = CreateOrchestrator(api, store, handler);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(total, result.PostedCount);
        Assert.Equal(CoreFirstSyncStatus.Completed, store.State.Status);
        Assert.All(handler.Limits, limit => Assert.Equal(SyncTableNames.CoreFirstSyncLimit, limit));
        var postedIds = api.Requests
            .SelectMany(request => request.Changes![SyncTableNames.Persons])
            .Select(row => row.GetProperty("core_id").GetString())
            .ToArray();
        Assert.Equal(total, postedIds.Length);
        Assert.Equal(total, postedIds.Distinct().Count());
        Assert.Equal("1", postedIds[0]);
        Assert.Equal(total.ToString(), postedIds[^1]);
    }

    [Fact]
    public async Task HandleAsync_read_failure_posts_unacknowledged_rows_before_the_checkpoint()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        var locations = new FakeFirstSyncHandler(SyncTableNames.Locations)
        {
            Pages = [[Row("""{"core_id":"9"}""")]],
        };
        var currencies = new FakeFirstSyncHandler(SyncTableNames.Currencies)
        {
            ReadException = new InvalidOperationException("currencies read failed"),
        };
        var orchestrator = CreateOrchestrator(api, store, locations, currencies);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(1, api.FirstSyncCount);
        var posted = Assert.Single(api.Requests[0].Changes!);
        Assert.Equal(SyncTableNames.Locations, posted.Key);
        Assert.Equal("9", posted.Value[0].GetProperty("core_id").GetString());
        Assert.Equal(CoreFirstSyncStatus.Failed, store.State.Status);
        Assert.Equal(SyncTableNames.Currencies, store.State.LastTable);
        Assert.Null(store.State.LastKey);
    }

    [Fact]
    public async Task HandleAsync_does_not_repost_lookups_after_they_were_accepted()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Failed);
        store.State.LastTable = SyncTableNames.Persons;
        store.State.LastKey = "100";
        store.State.LookupsAcknowledged = true;
        var statuses = new FakeFirstSyncHandler(SyncTableNames.ServiceStatuses)
        {
            Pages = [[Row("""{"core_id":"4","name_en":"Completed"}""")]],
        };
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [[Row("""{"core_id":"101"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, statuses, persons);

        var result = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(0, statuses.ReadCount);
        Assert.Equal(["100"], persons.AfterKeys);
    }

    [Fact]
    public async Task HandleAsync_reuses_the_batch_id_after_an_uncertain_timeout()
    {
        var api = new FakeClinicApi();
        api.ScriptedResults.Enqueue(new ClinicHttpResult<CoreFirstSyncResponse>(false, 0, null, "The request timed out."));
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [[Row("""{"core_id":"1"}""")], [Row("""{"core_id":"1"}""")]],
        };
        var orchestrator = CreateOrchestrator(api, store, persons);

        var failed = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.False(failed.Succeeded);
        Assert.Equal("FIRST_SYNC_TIMEOUT", store.State.LastError);
        var batchId = Assert.Single(api.Requests).BatchId;

        var resumed = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(resumed.Succeeded);
        Assert.Equal(batchId, api.Requests[1].BatchId);
        Assert.Null(store.State.PendingBatchId);
    }

    [Fact]
    public async Task HandleAsync_pauses_after_the_time_budget_and_resumes()
    {
        var api = new FakeClinicApi();
        var store = new InMemoryFirstSyncStateStore(CoreFirstSyncStatus.Pending);
        JsonElement[] page = [.. Enumerable.Range(1, SyncTableNames.CoreFirstSyncLimit).Select(i => Row($$"""{"core_id":"{{i}}"}"""))];
        var persons = new FakeFirstSyncHandler(SyncTableNames.Persons)
        {
            Pages = [page, page, page],
        };
        var orchestrator = CreateOrchestrator(api, store, persons);
        var now = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
        orchestrator.Clock = () => api.FirstSyncCount == 0
            ? now
            : now + CoreFirstSyncOrchestrator.Budget;

        var paused = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(paused.Succeeded);
        Assert.Equal(CoreFirstSyncStatus.InProgress, store.State.Status);
        Assert.Equal(1, api.FirstSyncCount);
        Assert.Equal(2, persons.ReadCount);
        Assert.Equal(SyncTableNames.CoreFirstSyncRowBudget, paused.PostedCount);

        var resumed = await orchestrator.HandleAsync(Registration, CustomerId, CancellationToken.None);

        Assert.True(resumed.Succeeded);
        Assert.Equal(CoreFirstSyncStatus.Completed, store.State.Status);
        Assert.Equal(2, api.FirstSyncCount);
        Assert.Equal(SyncTableNames.CoreFirstSyncLimit * 3, paused.PostedCount + resumed.PostedCount);
    }

    [Fact]
    public void Large_clinic_first_sync_stays_inside_the_api_rate_limit()
    {
        const int patients = 50_000;
        const int rows = patients * 5;
        int requests = (int)Math.Ceiling(rows / (double)SyncTableNames.CoreFirstSyncRowBudget);

        Assert.True(requests <= 600);
    }

    private static CoreFirstSyncOrchestrator CreateOrchestrator(
        IClinicApiClient api,
        ICoreFirstSyncStateStore store,
        params ICoreFirstSyncTableHandler[] handlers) =>
        new(api, handlers, store, NullLogger<CoreFirstSyncOrchestrator>.Instance);

    private static JsonElement Row(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class InMemoryFirstSyncStateStore(CoreFirstSyncStatus initialStatus) : ICoreFirstSyncStateStore
    {
        public CoreFirstSyncState State { get; private set; } = new() { Status = initialStatus };

        public CoreFirstSyncState Read(TenantRegistration registration) => State;

        public void Write(TenantRegistration registration, CoreFirstSyncState state) =>
            State = state;
    }

    private sealed class FakeFirstSyncHandler(string tableName) : ICoreFirstSyncTableHandler
    {
        public string TableName { get; } = tableName;

        public string ProcedureName => "dbo.SP_FakeFirstSync";

        public List<IReadOnlyList<JsonElement>> Pages { get; init; } = [];

        public int ReadCount { get; private set; }

        public List<string?> AfterKeys { get; } = [];

        public List<int> Limits { get; } = [];

        public Exception? ReadException { get; init; }

        public Task<IReadOnlyList<JsonElement>> ReadPageAsync(
            string? afterKey,
            int limit,
            CancellationToken cancellationToken)
        {
            ReadCount++;
            AfterKeys.Add(afterKey);
            Limits.Add(limit);
            if (ReadException is not null)
                throw ReadException;
            if (ReadCount - 1 < Pages.Count)
            {
                return Task.FromResult(Pages[ReadCount - 1]);
            }

            return Task.FromResult<IReadOnlyList<JsonElement>>([]);
        }
    }

    private sealed class FakeClinicApi : IClinicApiClient
    {
        public ClinicHttpResult<CoreFirstSyncResponse> FirstSyncResult { get; init; } =
            new(true, 200, new CoreFirstSyncResponse(), null);

        public int FirstSyncCount { get; private set; }

        public List<CoreFirstSyncRequest> Requests { get; } = [];

        public Queue<ClinicHttpResult<CoreFirstSyncResponse>> ScriptedResults { get; } = new();

        public Task<ClinicHttpResult<CorePullResponse>> PullAsync(
            CorePullRequest request,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(
            CorePushRequest request,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
            CoreFirstSyncRequest request,
            CancellationToken cancellationToken)
        {
            FirstSyncCount++;
            Requests.Add(request);
            if (ScriptedResults.Count > 0)
                return Task.FromResult(ScriptedResults.Dequeue());

            return Task.FromResult(FirstSyncResult);
        }

        public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(
            CoreAckRequest request,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
            Guid customerId,
            string productId,
            CancellationToken cancellationToken,
            string? apiKey = null) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
