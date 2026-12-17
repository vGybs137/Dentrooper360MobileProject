namespace Dentrooper360SyncService.Worker.Sync.Core.Push.Abstraction;

public interface ICorePushTableHandler
{
    string TableName { get; }

    Task<IReadOnlyList<CorePushClaimedChange>> ClaimAsync(
        Guid batchId,
        int limit,
        CancellationToken cancellationToken);
}
