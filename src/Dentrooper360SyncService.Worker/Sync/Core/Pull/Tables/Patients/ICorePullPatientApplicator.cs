namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Patients;

public interface ICorePullPatientApplicator
{
    Task<CorePullPatientApplyResult> ApplyAsync(CorePullPatientRow row, CancellationToken cancellationToken);
}
