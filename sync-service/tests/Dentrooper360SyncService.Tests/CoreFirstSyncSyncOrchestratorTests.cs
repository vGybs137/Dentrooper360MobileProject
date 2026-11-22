using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Sync.Core.FirstSync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public class CoreFirstSyncSyncOrchestratorTests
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

    private static CoreFirstSyncSyncOrchestrator CreateOrchestrator(
        IClinicApiClient api,
        ICoreFirstSyncStateStore store,
        params ICoreFirstSyncTableHandler[] handlers) =>
        new(api, handlers, store, NullLogger<CoreFirstSyncSyncOrchestrator>.Instance);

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

        public Task<IReadOnlyList<JsonElement>> ReadPageAsync(
            string? afterKey,
            int limit,
            CancellationToken cancellationToken)
        {
            ReadCount++;
            AfterKeys.Add(afterKey);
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
