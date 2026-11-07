using Dentrooper360SyncService.Sync.Orchestration;

namespace Dentrooper360SyncService.Sync.Status;

public sealed record SyncStatusSnapshot(
    DateTimeOffset CapturedAt,
    IReadOnlyList<string> InFlightCustomerIds,
    IReadOnlyList<TenantRuntimeStatus> Tenants,
    IReadOnlyList<SyncRunHistoryEntry> History);

public sealed record TenantRuntimeStatus(
    string CustomerId,
    bool InFlight,
    DateTimeOffset? CurrentStartedAt,
    bool? LastEligibilityCanSync,
    string? LastEligibilityReason,
    string? LicensedCustomerId,
    string? LicensedProductId,
    DateTimeOffset? LastEligibilityAt,
    SyncRunHistoryEntry? LastResult);

public sealed record SyncRunHistoryEntry(
    SyncRunStatus Status,
    string CustomerId,
    string TenantCode,
    Guid SyncRunId,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    string? ErrorMessage,
    int CreatedCount,
    int UpdatedCount,
    int DeletedCount,
    int FailedCount)
{
    public static SyncRunHistoryEntry FromResult(SyncRunResult result) =>
        new(
            result.Status,
            result.CustomerId,
            result.TenantCode,
            result.SyncRunId,
            result.StartedAt,
            result.CompletedAt,
            result.ErrorMessage,
            result.CreatedCount,
            result.UpdatedCount,
            result.DeletedCount,
            result.FailedCount);
}
