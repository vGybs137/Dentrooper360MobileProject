using Dentrooper360SyncService.Sync.Core.Ack.Context;

namespace Dentrooper360SyncService.Sync.Core.Ack.Orchestration;

public interface ICoreAckSyncOrchestrator
{
    Task<CoreAckSyncResult> HandleAsync(CoreAckSyncContext context, CancellationToken cancellationToken);
}

public sealed record CoreAckSyncResult(bool Succeeded, string? ErrorMessage);
