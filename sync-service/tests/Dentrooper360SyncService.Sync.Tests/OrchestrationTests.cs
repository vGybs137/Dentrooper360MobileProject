using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Sync.Tests;

public sealed class OrchestrationTests
{
    [Fact]
    public async Task Valid_tenant_starts_one_engine_run_and_records_success()
    {
        var engine = new RecordingEngine();
        var coordinator = CreateCoordinator(engine);
        var tenant = TenantSyncContext.ForTenant("CUST", "branch");

        var result = await coordinator.RunAsync(tenant, CancellationToken.None);

        Assert.Equal(SyncRunStatus.Succeeded, result.Status);
        Assert.Equal("CUST", result.CustomerId);
        Assert.Equal("branch", result.TenantCode);
        Assert.Null(result.ErrorMessage);
        var run = Assert.Single(engine.Runs);
        Assert.Equal("CUST", run.CustomerId);
        Assert.NotEqual(Guid.Empty, run.SyncRunId);
        Assert.Equal(run.SyncRunId, result.SyncRunId);
    }

    [Fact]
    public async Task Engine_exception_is_isolated_as_a_failed_result()
    {
        var engine = new ThrowingEngine(new InvalidOperationException("engine failed"));
        var coordinator = CreateCoordinator(engine);

        var result = await coordinator.RunAsync(TenantSyncContext.ForTenant("CUST", "branch"), CancellationToken.None);

        Assert.Equal(SyncRunStatus.Failed, result.Status);
        Assert.Equal("CUST", result.CustomerId);
        Assert.Equal("engine failed", result.ErrorMessage);
    }

    [Fact]
    public async Task Same_customer_cannot_run_twice_at_once()
    {
        var engine = new BlockingEngine();
        var coordinator = CreateCoordinator(engine);
        var tenant = TenantSyncContext.ForTenant("CUST", "branch");

        var first = coordinator.RunAsync(tenant, CancellationToken.None);
        await engine.Started.Task.WaitAsync(TimeSpan.FromSeconds(2));

        var skipped = await coordinator.RunAsync(tenant, CancellationToken.None);
        Assert.Equal(SyncRunStatus.Skipped, skipped.Status);
        Assert.Equal("CUST", skipped.CustomerId);

        engine.Release.TrySetResult();
        var completed = await first.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(SyncRunStatus.Succeeded, completed.Status);
        Assert.Equal(1, engine.StartedCount);
    }

    private static TenantSyncCoordinator CreateCoordinator(ISyncEngine engine) =>
        new(engine, new TenantExecutionLock(), NullLogger<TenantSyncCoordinator>.Instance);

    private sealed class RecordingEngine : ISyncEngine
    {
        public List<TenantSyncContext> Runs { get; } = [];

        public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            Runs.Add(context);
            return Task.FromResult(Succeeded(context));
        }
    }

    private sealed class ThrowingEngine(Exception exception) : ISyncEngine
    {
        public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken) =>
            throw exception;
    }

    private sealed class BlockingEngine : ISyncEngine
    {
        public TaskCompletionSource Started { get; } = new();
        public TaskCompletionSource Release { get; } = new();
        public int StartedCount;

        public async Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref StartedCount);
            Started.TrySetResult();
            await Release.Task.WaitAsync(cancellationToken);
            return Succeeded(context);
        }
    }

    private static SyncRunResult Succeeded(TenantSyncContext context)
    {
        var now = DateTimeOffset.UtcNow;
        return new SyncRunResult(
            SyncRunStatus.Succeeded,
            context.CustomerId,
            context.TenantCode,
            context.SyncRunId,
            now,
            now,
            null);
    }
}
