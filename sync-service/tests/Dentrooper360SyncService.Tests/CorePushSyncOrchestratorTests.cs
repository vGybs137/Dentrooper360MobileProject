using System.Text.Json;
using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Sql;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class CorePushSyncOrchestratorTests
{
    private static readonly Guid CustomerId = Guid.Parse("3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73");

    [Fact]
    public async Task HandleAsync_with_empty_claims_skips_push_and_ack()
    {
        var api = new FakeClinicApi();
        var ack = new FakeOutboxAck();
        var orchestrator = CreateOrchestrator(api, ack, new FakePushHandler(SyncTableNames.Persons));

        var result = await orchestrator.HandleAsync(CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(result.HasChanges);
        Assert.Equal(0, result.ClaimedCount);
        Assert.Equal(0, api.PushCount);
        Assert.Equal(0, ack.AckCount);
    }

    [Fact]
    public async Task HandleAsync_claims_in_api_order_pushes_then_acks()
    {
        var api = new FakeClinicApi();
        var ack = new FakeOutboxAck();
        var persons = new FakePushHandler(SyncTableNames.Persons)
        {
            Rows =
            [
                Change(0, """{"core_id":"1","mobile_id":"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"}"""),
            ],
        };
        var patients = new FakePushHandler(SyncTableNames.Patients)
        {
            Rows =
            [
                Change(1, """{"core_id":"2","mobile_id":"bbbbbbbb-cccc-dddd-eeee-ffffffffffff"}"""),
            ],
        };
        // Providers come before patients in API order; ensure claim order is recorded.
        var providers = new FakePushHandler(SyncTableNames.Providers)
        {
            Rows =
            [
                Change(0, """{"core_id":"9"}"""),
            ],
        };

        var orchestrator = CreateOrchestrator(api, ack, providers, persons, patients);
        var result = await orchestrator.HandleAsync(CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.True(result.HasChanges);
        Assert.Equal(3, result.ClaimedCount);
        Assert.Equal(1, api.PushCount);
        Assert.Equal(1, ack.AckCount);
        Assert.Equal(result.BatchId, ack.LastBatchId);
        Assert.True(persons.LastClaimOrder < providers.LastClaimOrder);
        Assert.True(providers.LastClaimOrder < patients.LastClaimOrder);

        Assert.NotNull(api.LastRequest);
        Assert.Equal(CustomerId.ToString(), api.LastRequest!.CustomerId);
        Assert.Equal(result.BatchId!.Value.ToString(), api.LastRequest.BatchId);
        Assert.Equal(3, CountChanges(api.LastRequest.Changes!));
        Assert.Single(api.LastRequest.Changes![SyncTableNames.Persons].Created);
        Assert.Single(api.LastRequest.Changes[SyncTableNames.Providers].Created);
        Assert.Single(api.LastRequest.Changes[SyncTableNames.Patients].Updated);
    }

    [Fact]
    public async Task HandleAsync_enforces_shared_batch_limit_across_tables()
    {
        var api = new FakeClinicApi();
        var ack = new FakeOutboxAck();
        var locations = new FakePushHandler(SyncTableNames.Locations)
        {
            Rows = Enumerable.Range(1, SyncTableNames.CorePushLimit)
                .Select(id => Change(0, $$"""{"core_id":"{{id}}"}"""))
                .ToArray(),
        };
        var persons = new FakePushHandler(SyncTableNames.Persons)
        {
            Rows = [Change(0, """{"core_id":"should-not-claim"}""")],
        };

        var orchestrator = CreateOrchestrator(api, ack, locations, persons);
        var result = await orchestrator.HandleAsync(CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(SyncTableNames.CorePushLimit + 1, result.ClaimedCount);
        Assert.Contains(api.Requests, request =>
            request.Changes!.ContainsKey(SyncTableNames.Persons)
            && request.Changes[SyncTableNames.Persons].Created.Count == 1);
    }

    [Fact]
    public async Task HandleAsync_claims_payments_while_an_earlier_table_has_a_backlog()
    {
        var api = new FakeClinicApi();
        var ack = new FakeOutboxAck();
        var locations = new FakePushHandler(SyncTableNames.Locations)
        {
            Rows = Enumerable.Range(1, SyncTableNames.CorePushLimit)
                .Select(id => Change(0, $$"""{"core_id":"{{id}}"}"""))
                .ToArray(),
        };
        var payments = new FakePushHandler(SyncTableNames.Payments)
        {
            Rows = [Change(0, """{"core_id":"5188"}""")],
        };

        var orchestrator = CreateOrchestrator(api, ack, locations, payments);
        var result = await orchestrator.HandleAsync(CustomerId, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Contains(api.Requests, request =>
            request.Changes!.ContainsKey(SyncTableNames.Payments)
            && request.Changes[SyncTableNames.Payments].Created.Count == 1);
    }

    [Fact]
    public async Task HandleAsync_skips_ack_when_push_fails()
    {
        var api = new FakeClinicApi
        {
            PushResult = new ClinicHttpResult<CorePushResponse>(false, 500, null, "boom"),
        };
        var ack = new FakeOutboxAck();
        var persons = new FakePushHandler(SyncTableNames.Persons)
        {
            Rows = [Change(0, """{"core_id":"1"}""")],
        };

        var orchestrator = CreateOrchestrator(api, ack, persons);
        var result = await orchestrator.HandleAsync(CustomerId, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.True(result.HasChanges);
        Assert.Equal("boom", result.ErrorMessage);
        Assert.Equal(1, api.PushCount);
        Assert.Equal(0, ack.AckCount);
    }

    [Fact]
    public async Task HandleAsync_acks_but_fails_when_push_returns_soft_errors()
    {
        var api = new FakeClinicApi
        {
            PushResult = new ClinicHttpResult<CorePushResponse>(
                true,
                200,
                new CorePushResponse
                {
                    Errors =
                    [
                        new ClinicApiError { Code = "CORE_PUSH_ROW", Message = "bad row" },
                    ],
                },
                null),
        };
        var ack = new FakeOutboxAck();
        var persons = new FakePushHandler(SyncTableNames.Persons)
        {
            Rows = [Change(0, """{"core_id":"1"}""")],
        };

        var orchestrator = CreateOrchestrator(api, ack, persons);
        var result = await orchestrator.HandleAsync(CustomerId, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(1, ack.AckCount);
        Assert.Equal("bad row", result.ErrorMessage);
    }

    [Fact]
    public void ToTableChanges_buckets_operations()
    {
        var changes = CorePushSyncOrchestrator.ToTableChanges(
        [
            Change(0, """{"core_id":"1"}"""),
            Change(1, """{"core_id":"2"}"""),
            Change(2, """{"core_id":"3"}"""),
        ]);

        Assert.Single(changes.Created);
        Assert.Single(changes.Updated);
        Assert.Single(changes.Deleted);
    }

    private static CorePushSyncOrchestrator CreateOrchestrator(
        FakeClinicApi api,
        FakeOutboxAck ack,
        params ICorePushTableHandler[] handlers) =>
        new(api, handlers, ack, NullLogger<CorePushSyncOrchestrator>.Instance);

    private static CorePushClaimedChange Change(byte operation, string json) =>
        new(operation, JsonDocument.Parse(json).RootElement.Clone());

    private static int CountChanges(IReadOnlyDictionary<string, SyncTableChanges> changes) =>
        changes.Values.Sum(table => table.Created.Count + table.Updated.Count + table.Deleted.Count);

    private sealed class FakePushHandler(string tableName) : ICorePushTableHandler
    {
        private static int s_claimSequence;

        public string TableName { get; } = tableName;

        public IReadOnlyList<CorePushClaimedChange> Rows { get; init; } = [];

        public int ClaimCount { get; private set; }

        public int? LastLimit { get; private set; }

        public int LastClaimOrder { get; private set; }

        private Queue<CorePushClaimedChange>? _pending;

        public Task<IReadOnlyList<CorePushClaimedChange>> ClaimAsync(
            Guid batchId,
            int limit,
            CancellationToken cancellationToken)
        {
            ClaimCount++;
            LastLimit = limit;
            LastClaimOrder = Interlocked.Increment(ref s_claimSequence);
            _pending ??= new Queue<CorePushClaimedChange>(Rows);

            var taken = new List<CorePushClaimedChange>();
            while (taken.Count < limit && _pending.Count > 0)
            {
                taken.Add(_pending.Dequeue());
            }

            return Task.FromResult<IReadOnlyList<CorePushClaimedChange>>(taken);
        }
    }

    private sealed class FakeOutboxAck : ICorePushOutboxAcknowledger
    {
        public int AckCount { get; private set; }

        public Guid? LastBatchId { get; private set; }

        public Task<int> AcknowledgeAsync(Guid batchId, CancellationToken cancellationToken)
        {
            AckCount++;
            LastBatchId = batchId;
            return Task.FromResult(1);
        }
    }

    private sealed class FakeClinicApi : IClinicApiClient
    {
        public ClinicHttpResult<CorePushResponse> PushResult { get; init; } =
            new(true, 200, new CorePushResponse(), null);

        public int PushCount { get; private set; }

        public CorePushRequest? LastRequest { get; private set; }

        public List<CorePushRequest> Requests { get; } = [];

        public Task<ClinicHttpResult<CorePullResponse>> PullAsync(
            CorePullRequest request,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ClinicHttpResult<CorePushResponse>> PushAsync(
            CorePushRequest request,
            CancellationToken cancellationToken)
        {
            PushCount++;
            LastRequest = request;
            Requests.Add(request);
            return Task.FromResult(PushResult);
        }

        public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
            CoreFirstSyncRequest request,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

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
