using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Sync.Tests;

public sealed class SchedulingTests
{
    [Fact]
    public async Task Cancellation_during_the_interval_stops_cleanly()
    {
        var engine = new RecordingEngine();
        var scheduler = CreateScheduler(engine, TimeSpan.FromSeconds(30));
        using var cancellation = new CancellationTokenSource();

        var loop = scheduler.RunAsync(TenantSyncContext.ForTenant("CUST", "branch"), cancellation.Token);
        await engine.FirstRun.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(1, engine.RunCount);
    }

    [Fact]
    public async Task Engine_exception_does_not_stop_the_scheduler()
    {
        var engine = new FailThenSucceedEngine();
        var scheduler = CreateScheduler(engine, TimeSpan.FromMilliseconds(20));
        using var cancellation = new CancellationTokenSource();

        var loop = scheduler.RunAsync(TenantSyncContext.ForTenant("CUST", "branch"), cancellation.Token);
        await engine.SecondRun.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.True(engine.RunCount >= 2);
        Assert.Equal(1, engine.FailureCount);
    }

    private static SyncScheduler CreateScheduler(ISyncEngine engine, TimeSpan interval) =>
        new(
            new TenantSyncCoordinator(engine, new TenantExecutionLock(), NullLogger<TenantSyncCoordinator>.Instance),
            NullLogger<SyncScheduler>.Instance)
        {
            Interval = interval,
        };

    private sealed class RecordingEngine : ISyncEngine
    {
        public TaskCompletionSource FirstRun { get; } = new();
        public int RunCount;

        public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref RunCount);
            FirstRun.TrySetResult();
            return Task.FromResult(Succeeded(context));
        }
    }

    private sealed class FailThenSucceedEngine : ISyncEngine
    {
        public TaskCompletionSource SecondRun { get; } = new();
        public int RunCount;
        public int FailureCount;

        public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            var run = Interlocked.Increment(ref RunCount);
            if (run == 1)
            {
                Interlocked.Increment(ref FailureCount);
                throw new InvalidOperationException("engine failed");
            }

            SecondRun.TrySetResult();
            return Task.FromResult(Succeeded(context));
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
