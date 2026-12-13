using Clinic.Sync.Core.Ack.Context;

namespace Clinic.Sync.Core.Ack.Orchestration;

public interface ICoreAckSyncOrchestrator
{
    Task HandleAsync(CoreAckSyncContext context, CancellationToken cancellationToken);
}
