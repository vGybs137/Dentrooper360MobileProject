namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;

public sealed record CorePullPatientApplyResult(
    string MobileId,
    string? CoreId,
    byte Operation,
    bool Succeeded,
    string? ErrorCode,
    string? ErrorMessage);
