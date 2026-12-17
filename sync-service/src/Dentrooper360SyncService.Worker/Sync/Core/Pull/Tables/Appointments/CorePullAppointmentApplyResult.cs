namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;

public sealed record CorePullAppointmentApplyResult(
    string MobileId,
    string? CoreId,
    byte Operation,
    bool Succeeded,
    string? ErrorCode,
    string? ErrorMessage);
