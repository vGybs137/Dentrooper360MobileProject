namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Appointments;

public interface ICorePullAppointmentApplicator
{
    Task<CorePullAppointmentApplyResult> ApplyAsync(CorePullAppointmentRow row, CancellationToken cancellationToken);
}
