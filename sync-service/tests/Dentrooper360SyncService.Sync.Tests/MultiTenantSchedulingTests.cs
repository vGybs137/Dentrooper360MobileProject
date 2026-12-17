using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Sync.Tests;

public sealed class MultiTenantSchedulingTests
{
    [Fact]
    public async Task Schedules_all_enabled_tenants_each_round()
    {
        var engine = new RecordingEngine();
        var registry = new StaticRegistry(
            CreateTenant("A"),
            CreateTenant("B"));
        var scheduler = CreateScheduler(engine, registry, new AllowAllTenantSyncEligibility(), maxConcurrent: 4);

        using var cancellation = new CancellationTokenSource();
        var loop = scheduler.RunAsync(cancellation.Token);

        await engine.WaitForCustomersAsync(["A", "B"], TimeSpan.FromSeconds(2));
        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Contains("A", engine.Customers);
        Assert.Contains("B", engine.Customers);
    }

    [Fact]
    public async Task Skips_tenants_denied_by_eligibility()
    {
        var engine = new RecordingEngine();
        var registry = new StaticRegistry(CreateTenant("A"), CreateTenant("B"));
        var eligibility = new MapEligibility(new Dictionary<string, TenantEligibilityResult>
        {
            ["A"] = TenantEligibilityResult.Allow("A", "prod"),
            ["B"] = TenantEligibilityResult.Deny("license invalid"),
        });
        var scheduler = CreateScheduler(engine, registry, eligibility, maxConcurrent: 4);

        using var cancellation = new CancellationTokenSource();
        var loop = scheduler.RunAsync(cancellation.Token);

        await engine.WaitForCustomersAsync(["A"], TimeSpan.FromSeconds(2));
        await Task.Delay(50);
        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Contains("A", engine.Customers);
        Assert.DoesNotContain("B", engine.Customers);
    }

    [Fact]
    public async Task Uses_licensed_identity_from_eligibility()
    {
        var engine = new RecordingEngine();
        var registry = new StaticRegistry(CreateTenant("on-premise"));
        var eligibility = new MapEligibility(new Dictionary<string, TenantEligibilityResult>
        {
            ["on-premise"] = TenantEligibilityResult.Allow(
                Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee").ToString("D"),
                "dentrooper360"),
        });
        var scheduler = CreateScheduler(engine, registry, eligibility, maxConcurrent: 1);

        using var cancellation = new CancellationTokenSource();
        var loop = scheduler.RunAsync(cancellation.Token);

        await engine.FirstRun.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));

        var run = Assert.Single(engine.Contexts);
        Assert.Equal("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", run.CustomerId);
        Assert.Equal("dentrooper360", run.TenantCode);
    }

    [Fact]
    public async Task Honors_max_concurrent_tenants()
    {
        var engine = new BlockingEngine(expectedConcurrentMaxProbe: 2);
        var registry = new StaticRegistry(
            CreateTenant("A"),
            CreateTenant("B"),
            CreateTenant("C"),
            CreateTenant("D"));
        var scheduler = CreateScheduler(engine, registry, new AllowAllTenantSyncEligibility(), maxConcurrent: 2);

        using var cancellation = new CancellationTokenSource();
        var loop = scheduler.RunAsync(cancellation.Token);

        await engine.ReachedCap.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(engine.MaxObservedConcurrent <= 2);

        engine.ReleaseAll();
        await engine.WaitForRunCountAsync(4, TimeSpan.FromSeconds(2));
        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Tenant_failure_does_not_stop_other_tenants()
    {
        var engine = new SelectiveFailEngine("B");
        var registry = new StaticRegistry(CreateTenant("A"), CreateTenant("B"), CreateTenant("C"));
        var scheduler = CreateScheduler(engine, registry, new AllowAllTenantSyncEligibility(), maxConcurrent: 3);

        using var cancellation = new CancellationTokenSource();
        var loop = scheduler.RunAsync(cancellation.Token);

        await engine.WaitForCustomersAsync(["A", "C"], TimeSpan.FromSeconds(2));
        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Contains("A", engine.Customers);
        Assert.Contains("C", engine.Customers);
        Assert.True(engine.FailureCount >= 1);
    }

    [Fact]
    public async Task Cancellation_during_interval_stops_cleanly()
    {
        var engine = new RecordingEngine();
        var registry = new StaticRegistry(CreateTenant("A"));
        var scheduler = CreateScheduler(engine, registry, new AllowAllTenantSyncEligibility(), maxConcurrent: 1);

        using var cancellation = new CancellationTokenSource();
        var loop = scheduler.RunAsync(cancellation.Token);
        await engine.FirstRun.Task.WaitAsync(TimeSpan.FromSeconds(2));

        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));
    }

    private static MultiTenantSyncScheduler CreateScheduler(
        ISyncEngine engine,
        ITenantRegistry registry,
        ITenantSyncEligibility eligibility,
        int maxConcurrent) =>
        new(
            registry,
            new TenantSyncCoordinator(engine, new TenantExecutionLock(), NullLogger<TenantSyncCoordinator>.Instance),
            eligibility,
            NullLogger<MultiTenantSyncScheduler>.Instance)
        {
            Interval = TimeSpan.FromMilliseconds(30),
            MaxConcurrentTenants = maxConcurrent,
        };

    private static TenantRegistration CreateTenant(string customerId) =>
        new(
            customerId,
            customerId,
            Enabled: true,
            ConfigDirectory: $@"C:\tenants\{customerId}",
            Server: "sql",
            Database: "db",
            RuntimeSqlLogin: "login");

    private sealed class StaticRegistry(params TenantRegistration[] tenants) : ITenantRegistry
    {
        public IReadOnlyList<TenantRegistration> GetEnabledTenants() => tenants;

        public IReadOnlyList<TenantRegistration> GetAllTenants() => tenants;

        public void Reload()
        {
        }
    }

    private sealed class MapEligibility(Dictionary<string, TenantEligibilityResult> map) : ITenantSyncEligibility
    {
        public Task<TenantEligibilityResult> EvaluateAsync(
            TenantRegistration tenant,
            CancellationToken cancellationToken) =>
            Task.FromResult(map[tenant.CustomerId]);
    }

    private sealed class RecordingEngine : ISyncEngine
    {
        private readonly object _gate = new();
        private readonly HashSet<string> _customers = new(StringComparer.Ordinal);
        private readonly List<TenantSyncContext> _contexts = [];

        public TaskCompletionSource FirstRun { get; } = new();
        public IReadOnlyCollection<string> Customers
        {
            get
            {
                lock (_gate)
                {
                    return _customers.ToArray();
                }
            }
        }

        public IReadOnlyList<TenantSyncContext> Contexts
        {
            get
            {
                lock (_gate)
                {
                    return _contexts.ToArray();
                }
            }
        }

        public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            lock (_gate)
            {
                _customers.Add(context.CustomerId);
                _contexts.Add(context);
            }

            FirstRun.TrySetResult();
            return Task.FromResult(Succeeded(context));
        }

        public async Task WaitForCustomersAsync(IEnumerable<string> expected, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (expected.All(Customers.Contains))
                {
                    return;
                }

                await Task.Delay(10);
            }

            throw new TimeoutException($"Timed out waiting for customers {string.Join(",", expected)}. Saw {string.Join(",", Customers)}.");
        }
    }

    private sealed class SelectiveFailEngine(string failingCustomerId) : ISyncEngine
    {
        private readonly object _gate = new();
        private readonly HashSet<string> _customers = new(StringComparer.Ordinal);

        public int FailureCount;
        public IReadOnlyCollection<string> Customers
        {
            get
            {
                lock (_gate)
                {
                    return _customers.ToArray();
                }
            }
        }

        public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            if (string.Equals(context.CustomerId, failingCustomerId, StringComparison.Ordinal))
            {
                Interlocked.Increment(ref FailureCount);
                throw new InvalidOperationException("tenant failed");
            }

            lock (_gate)
            {
                _customers.Add(context.CustomerId);
            }

            return Task.FromResult(Succeeded(context));
        }

        public async Task WaitForCustomersAsync(IEnumerable<string> expected, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (expected.All(Customers.Contains))
                {
                    return;
                }

                await Task.Delay(10);
            }

            throw new TimeoutException($"Timed out waiting for customers {string.Join(",", expected)}.");
        }
    }

    private sealed class BlockingEngine(int expectedConcurrentMaxProbe) : ISyncEngine
    {
        private int _current;
        private int _max;
        private int _runs;
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource ReachedCap { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int MaxObservedConcurrent => Volatile.Read(ref _max);

        public void ReleaseAll() => _release.TrySetResult();

        public async Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            var current = Interlocked.Increment(ref _current);
            Interlocked.Increment(ref _runs);

            while (true)
            {
                var observed = Volatile.Read(ref _max);
                if (current <= observed || Interlocked.CompareExchange(ref _max, current, observed) == observed)
                {
                    break;
                }
            }

            if (current >= expectedConcurrentMaxProbe)
            {
                ReachedCap.TrySetResult();
            }

            await _release.Task.WaitAsync(cancellationToken);
            Interlocked.Decrement(ref _current);
            return Succeeded(context);
        }

        public async Task WaitForRunCountAsync(int count, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (Volatile.Read(ref _runs) >= count)
                {
                    return;
                }

                await Task.Delay(10);
            }

            throw new TimeoutException($"Timed out waiting for {count} runs.");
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
