using Dentrooper360SyncService.Sync.Orchestration;

namespace Dentrooper360SyncService.Sync.Status;

public interface ISyncStatusStore
{
    void MarkStarted(string customerId, string tenantCode, DateTimeOffset startedAt);

    void RecordResult(SyncRunResult result);

    void RecordEligibility(
        string customerId,
        bool canSync,
        string? reason,
        string? licensedCustomerId = null,
        string? licensedProductId = null);

    SyncStatusSnapshot GetSnapshot(int historyLimit = 50);
}
