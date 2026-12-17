namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Persons;

public interface ICorePullPersonApplicator
{
    Task<CorePullPersonApplyResult> ApplyAsync(
        Guid customerId,
        CorePullPersonRow row,
        CancellationToken cancellationToken);
}
