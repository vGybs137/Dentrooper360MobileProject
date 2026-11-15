using Dentrooper360SyncService.Sync.Concurrency;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Status;
using Dentrooper360SyncService.Sync.Tenant;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Sync.Tests;

public sealed class ManualSyncSchedulingTests
{
    [Fact]
    public async Task Manual_sync_wakes_scheduler_and_records_status()
    {
        var engine = new GateEngine();
        var registry = new StaticRegistry(CreateTenant("A"), CreateTenant("B"));
        var status = new InMemorySyncStatusStore();
        var manual = new ManualSyncQueue();
        var scheduler = new MultiTenantSyncScheduler(
            registry,
            new TenantSyncCoordinator(engine, new TenantExecutionLock(), NullLogger<TenantSyncCoordinator>.Instance),
            new AllowAllTenantSyncEligibility(),
            NullLogger<MultiTenantSyncScheduler>.Instance,
            status,
            manual)
        {
            Interval = TimeSpan.FromSeconds(30),
            MaxConcurrentTenants = 2,
        };

        using var cancellation = new CancellationTokenSource();
        var loop = scheduler.RunAsync(cancellation.Token);

        await engine.WaitForCustomersAsync(["A", "B"], TimeSpan.FromSeconds(2));
        engine.ResetCustomers();

        manual.Enqueue("B");
        await engine.WaitForCustomersAsync(["B"], TimeSpan.FromSeconds(2));

        var snapshot = status.GetSnapshot();
        Assert.Contains(snapshot.History, entry => entry.CustomerId == "B");
        Assert.Contains(snapshot.Tenants, tenant => tenant.CustomerId == "B" && tenant.LastEligibilityCanSync == true);

        await cancellation.CancelAsync();
        await loop.WaitAsync(TimeSpan.FromSeconds(2));
    }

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

    private sealed class GateEngine : ISyncEngine
    {
        private readonly object _gate = new();
        private readonly HashSet<string> _customers = new(StringComparer.Ordinal);

        public Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
        {
            lock (_gate)
            {
                _customers.Add(context.CustomerId);
            }

            var now = DateTimeOffset.UtcNow;
            return Task.FromResult(new SyncRunResult(
                SyncRunStatus.Succeeded,
                context.CustomerId,
                context.TenantCode,
                context.SyncRunId,
                now,
                now,
                null));
        }

        public void ResetCustomers()
        {
            lock (_gate)
            {
                _customers.Clear();
            }
        }

        public async Task WaitForCustomersAsync(IEnumerable<string> expected, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                lock (_gate)
                {
                    if (expected.All(_customers.Contains))
                    {
                        return;
                    }
                }

                await Task.Delay(10);
            }

            throw new TimeoutException("Timed out waiting for manual sync customers.");
        }
    }
}
