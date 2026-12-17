namespace Dentrooper360SyncService.Worker.Sync.Core.Push.Sql;

public interface ICorePushOutboxAcknowledger
{
    Task<int> AcknowledgeAsync(Guid batchId, CancellationToken cancellationToken);
}
