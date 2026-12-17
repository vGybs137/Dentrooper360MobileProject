namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;

public interface ICorePullPatientApplicator
{
    Task<CorePullPatientApplyResult> ApplyAsync(
        Guid customerId,
        CorePullPatientRow row,
        CancellationToken cancellationToken);
}
