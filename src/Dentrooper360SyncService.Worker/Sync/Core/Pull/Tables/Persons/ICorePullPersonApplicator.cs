namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Persons;

public interface ICorePullPersonApplicator
{
    Task<CorePullPersonApplyResult> ApplyAsync(CorePullPersonRow row, CancellationToken cancellationToken);
}
