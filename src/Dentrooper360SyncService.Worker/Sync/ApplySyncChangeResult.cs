namespace Dentrooper360SyncService.Sync;

public sealed record ApplySyncChangeResult(
    bool Succeeded,
    string? CoreId,
    string? ErrorCode,
    string? ErrorMessage);
