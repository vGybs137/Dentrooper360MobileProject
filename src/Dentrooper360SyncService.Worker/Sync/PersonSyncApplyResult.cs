namespace Dentrooper360SyncService.Sync;

public sealed record PersonSyncApplyResult(
    string MobileId,
    string? CoreId,
    byte Operation,
    bool Succeeded,
    string? ErrorCode,
    string? ErrorMessage);
