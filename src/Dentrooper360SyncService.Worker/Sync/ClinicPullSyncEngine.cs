using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Sync.Core.Ack.Context;
using Dentrooper360SyncService.Sync.Core.Ack.Orchestration;
using Dentrooper360SyncService.Sync.Core.Pull.Orchestration;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Tenant;

namespace Dentrooper360SyncService.Sync;

public sealed class ClinicPullSyncEngine(
    ClinicSettings settings,
    ICorePullSyncOrchestrator pullOrchestrator,
    ICoreAckSyncOrchestrator ackOrchestrator,
    ILogger<ClinicPullSyncEngine> logger) : ISyncEngine
{
    public async Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var startedAt = DateTimeOffset.UtcNow;

        if (!settings.IsConfigured)
        {
            logger.LogWarning("Clinic API is not configured. Sync run {SyncRunId} did not start.", context.SyncRunId);
            return Failed(context, startedAt, "Clinic API is not configured.");
        }

        var customerId = settings.CustomerId ?? InstalledServiceSettings.TryParseGuid(context.CustomerId);

        if (customerId is null)
        {
            logger.LogWarning(
                "Clinic customer id is not a valid GUID. Sync run {SyncRunId} did not start.",
                context.SyncRunId);
            return Failed(context, startedAt, "Clinic customer id is not a valid GUID.");
        }

        var pull = await pullOrchestrator.HandleAsync(customerId.Value, cancellationToken);

        if (!pull.Succeeded)
        {
            logger.LogWarning(
                "Clinic pull failed for sync run {SyncRunId}. {ErrorMessage}",
                context.SyncRunId,
                pull.ErrorMessage);
            return Failed(context, startedAt, pull.ErrorMessage ?? "Clinic API pull failed.");
        }

        if (!pull.HasChanges || pull.Context is null)
        {
            logger.LogInformation("Clinic pull for sync run {SyncRunId} returned no changes.", context.SyncRunId);
            return Completed(context, startedAt, SyncRunStatus.Succeeded, null);
        }

        var pullContext = pull.Context;
        var failedCount = pullContext.Errors.Count + pullContext.Conflicts.Count;
        var ack = await ackOrchestrator.HandleAsync(
            new CoreAckSyncContext
            {
                CustomerId = customerId.Value,
                BatchId = pullContext.Batch.BatchId,
                Created = pullContext.Created,
                Errors = pullContext.Errors,
                Conflicts = pullContext.Conflicts,
            },
            cancellationToken);

        if (!ack.Succeeded)
        {
            logger.LogWarning(
                "Clinic ack failed for sync run {SyncRunId}. {ErrorMessage}",
                context.SyncRunId,
                ack.ErrorMessage);

            return Completed(
                context,
                startedAt,
                SyncRunStatus.Failed,
                ack.ErrorMessage ?? "Clinic API ack failed.",
                pullContext.CreatedCount,
                pullContext.UpdatedCount,
                pullContext.DeletedCount,
                failedCount);
        }

        var status = failedCount > 0 ? SyncRunStatus.Failed : SyncRunStatus.Succeeded;
        var errorMessage = failedCount == 0
            ? null
            : pullContext.Errors.Count > 0
                ? pullContext.Errors[0].Message
                : pullContext.Conflicts[0].Message;

        logger.LogInformation(
            "Clinic pull for sync run {SyncRunId} finished with status {Status}. Created={CreatedCount}, Updated={UpdatedCount}, Deleted={DeletedCount}, Failed={FailedCount}.",
            context.SyncRunId,
            status,
            pullContext.CreatedCount,
            pullContext.UpdatedCount,
            pullContext.DeletedCount,
            failedCount);

        return Completed(
            context,
            startedAt,
            status,
            errorMessage,
            pullContext.CreatedCount,
            pullContext.UpdatedCount,
            pullContext.DeletedCount,
            failedCount);
    }

    private static SyncRunResult Failed(TenantSyncContext context, DateTimeOffset startedAt, string errorMessage) =>
        Completed(context, startedAt, SyncRunStatus.Failed, errorMessage);

    private static SyncRunResult Completed(
        TenantSyncContext context,
        DateTimeOffset startedAt,
        SyncRunStatus status,
        string? errorMessage,
        int createdCount = 0,
        int updatedCount = 0,
        int deletedCount = 0,
        int failedCount = 0) =>
        new(
            status,
            context.CustomerId,
            context.TenantCode,
            context.SyncRunId,
            startedAt,
            DateTimeOffset.UtcNow,
            errorMessage,
            createdCount,
            updatedCount,
            deletedCount,
            failedCount);
}
