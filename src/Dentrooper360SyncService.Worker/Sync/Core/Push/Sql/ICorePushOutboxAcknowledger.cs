namespace Dentrooper360SyncService.Sync.Core.Push.Sql;

public interface ICorePushOutboxAcknowledger
{
    Task<int> AcknowledgeAsync(Guid batchId, CancellationToken cancellationToken);
}
