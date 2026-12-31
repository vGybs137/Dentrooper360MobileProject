namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;

public sealed record CorePullAppointmentRow(
    byte Operation,
    string OperationId,
    string MobileId,
    string? CoreId,
    string? ProviderId,
    string? PatientId,
    string? TypeId,
    string? LocationId,
    string? Subject,
    string? Status,
    string? Description,
    DateTimeOffset? StartTime,
    DateTimeOffset? EndTime);
