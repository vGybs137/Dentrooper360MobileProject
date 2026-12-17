namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;

public sealed record CorePullPersonApplyResult(
    string MobileId,
    string? CoreId,
    byte Operation,
    bool Succeeded,
    string? ErrorCode,
    string? ErrorMessage);
