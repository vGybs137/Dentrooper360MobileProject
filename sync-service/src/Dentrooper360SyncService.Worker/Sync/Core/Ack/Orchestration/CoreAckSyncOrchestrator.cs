using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Sync.Core.Ack.Context;

namespace Dentrooper360SyncService.Worker.Sync.Core.Ack.Orchestration;

public sealed class CoreAckSyncOrchestrator(
    IClinicApiClient clinicApi,
    ILogger<CoreAckSyncOrchestrator> logger) : ICoreAckSyncOrchestrator
{
    public async Task<CoreAckSyncResult> HandleAsync(CoreAckSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var ack = await clinicApi.AckAsync(
            new CoreAckRequest
            {
                CustomerId = context.CustomerId.ToString(),
                BatchId = context.BatchId.ToString(),
                Created = context.Created,
                Errors = context.Errors,
                Conflicts = context.Conflicts,
            },
            cancellationToken);

        if (!ack.Succeeded)
        {
            logger.LogWarning("Clinic ack failed. {ErrorMessage}", ack.ErrorMessage);
            return new CoreAckSyncResult(false, ack.ErrorMessage ?? "Clinic API ack failed.");
        }

        return new CoreAckSyncResult(true, null);
    }
}
