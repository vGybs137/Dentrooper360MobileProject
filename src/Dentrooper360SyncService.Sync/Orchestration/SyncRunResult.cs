namespace Dentrooper360SyncService.Sync.Orchestration;

public sealed record SyncRunResult(
    SyncRunStatus Status,
    string CustomerId,
    string TenantCode,
    Guid SyncRunId,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    string? ErrorMessage,
    int CreatedCount = 0,
    int UpdatedCount = 0,
    int DeletedCount = 0,
    int FailedCount = 0);
