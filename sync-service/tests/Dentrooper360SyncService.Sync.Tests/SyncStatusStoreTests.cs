using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Status;
using Xunit;

namespace Dentrooper360SyncService.Sync.Tests;

public sealed class SyncStatusStoreTests
{
    [Fact]
    public void Records_in_flight_eligibility_results_and_history()
    {
        var store = new InMemorySyncStatusStore(maxHistory: 2);
        store.RecordEligibility("A", canSync: true, reason: null, licensedCustomerId: "A", licensedProductId: "p");
        store.MarkStarted("A", "p", DateTimeOffset.UtcNow);

        var started = store.GetSnapshot();
        Assert.Contains("A", started.InFlightCustomerIds);
        Assert.True(Assert.Single(started.Tenants).InFlight);

        var result = new SyncRunResult(
            SyncRunStatus.Succeeded,
            "A",
            "p",
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddSeconds(-1),
            DateTimeOffset.UtcNow,
            null,
            CreatedCount: 1);

        store.RecordResult(result);
        store.RecordResult(result with { SyncRunId = Guid.NewGuid(), Status = SyncRunStatus.Failed, ErrorMessage = "boom" });
        store.RecordResult(result with { SyncRunId = Guid.NewGuid(), Status = SyncRunStatus.Succeeded });

        var snapshot = store.GetSnapshot(historyLimit: 10);
        Assert.Empty(snapshot.InFlightCustomerIds);
        Assert.Equal(2, snapshot.History.Count);
        Assert.Equal(SyncRunStatus.Succeeded, snapshot.History[0].Status);
        Assert.Equal(SyncRunStatus.Failed, snapshot.History[1].Status);
        var tenant = Assert.Single(snapshot.Tenants);
        Assert.Equal(SyncRunStatus.Succeeded, tenant.LastResult!.Status);
        Assert.True(tenant.LastEligibilityCanSync);
    }
}
