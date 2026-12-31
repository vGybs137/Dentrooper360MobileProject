using Dentrooper360SyncService.Worker.Clinic;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Sync.Core.Ack.Context;
using Dentrooper360SyncService.Worker.Sync.Core.Ack.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Context;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.Pull;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Orchestration;
using Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Context;
using Dentrooper360SyncService.Worker.Sync.Core.Push.Orchestration;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Tenant;
using Dentrooper360SyncService.Worker.Tenant;

namespace Dentrooper360SyncService.Worker.Sync;

public sealed class ClinicSyncEngine(
    ITenantRegistry tenantRegistry,
    ITenantClinicSettingsResolver clinicSettingsResolver,
    ITenantCoreDatabaseFactory databaseFactory,
    ITenantAuthSessionProvider authSessionProvider,
    ITenantRuntimeAccessor runtimeAccessor,
    ICoreFirstSyncStateStore firstSyncStateStore,
    ICoreFirstSyncOrchestrator firstSyncOrchestrator,
    ICorePullSyncOrchestrator pullOrchestrator,
    ICoreAckSyncOrchestrator ackOrchestrator,
    ICorePushSyncOrchestrator pushOrchestrator,
    IPersonPhotoSyncOrchestrator photoSyncOrchestrator,
    ILogger<ClinicSyncEngine> logger) : ISyncEngine
{
    public async Task<SyncRunResult> RunAsync(TenantSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var startedAt = DateTimeOffset.UtcNow;

        var customerId = InstalledServiceSettings.TryParseGuid(context.CustomerId);
        if (customerId is null)
        {
            logger.LogWarning(
                "Clinic customer id is not a valid GUID. Sync run {SyncRunId} did not start.",
                context.SyncRunId);
            return Failed(context, startedAt, "Clinic customer id is not a valid GUID.");
        }

        var registration = FindRegistration(context);
        if (registration is null)
        {
            logger.LogWarning(
                "No tenant registration was found for customer {CustomerId}. Sync run {SyncRunId} did not start.",
                context.CustomerId,
                context.SyncRunId);
            return Failed(context, startedAt, "No tenant registration was found for the sync run.");
        }

        var clinic = clinicSettingsResolver.Resolve(registration);
        if (!clinic.IsConfigured)
        {
            logger.LogWarning(
                "Clinic API is not configured for customer {CustomerId}. Sync run {SyncRunId} did not start.",
                context.CustomerId,
                context.SyncRunId);
            return Failed(context, startedAt, "Clinic API is not configured.");
        }

        CoreDatabase database;
        try
        {
            database = databaseFactory.GetDatabase(registration);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Tenant database could not be opened for customer {CustomerId}. Sync run {SyncRunId} did not start.",
                context.CustomerId,
                context.SyncRunId);
            return Failed(context, startedAt, "Tenant database could not be opened.");
        }

        var authSession = authSessionProvider.GetOrCreate(registration);
        var productId = string.IsNullOrWhiteSpace(context.TenantCode) ? registration.TenantCode : context.TenantCode;
        if (string.IsNullOrWhiteSpace(productId))
        {
            return Failed(context, startedAt, "Clinic authentication requires a product id.");
        }

        // Provisioning and refresh resolve the Clinic API URL and key from the tenant runtime.
        using (runtimeAccessor.Begin(new TenantRuntime(registration, clinic, database, authSession)))
        {
            CoreAuthSessionResult established;
            try
            {
                established = await authSession.EstablishAsync(customerId.Value, productId, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Clinic authentication failed for customer {CustomerId}. Sync run {SyncRunId} did not start.",
                    context.CustomerId,
                    context.SyncRunId);
                return Failed(context, startedAt, "Clinic authentication failed.");
            }

            if (!established.Succeeded)
            {
                logger.LogWarning(
                    "Clinic authentication is unavailable for customer {CustomerId}. {ErrorMessage}",
                    context.CustomerId,
                    established.ErrorMessage);
                return Failed(context, startedAt, established.ErrorMessage ?? "Clinic authentication failed.");
            }

            return await RunFirstSyncThenPullAckPushAsync(
                context,
                registration,
                customerId.Value,
                startedAt,
                cancellationToken);
        }
    }

    private async Task<SyncRunResult> RunFirstSyncThenPullAckPushAsync(
        TenantSyncContext context,
        TenantRegistration registration,
        Guid customerId,
        DateTimeOffset startedAt,
        CancellationToken cancellationToken)
    {
        CoreFirstSyncResult? firstSync = null;
        if (!firstSyncStateStore.IsCompleted(registration))
        {
            firstSync = await firstSyncOrchestrator.HandleAsync(registration, customerId, cancellationToken);
            if (!firstSync.Succeeded)
            {
                logger.LogWarning(
                    "Core first sync failed for sync run {SyncRunId}. Incremental sync will still run. {ErrorMessage}",
                    context.SyncRunId,
                    firstSync.ErrorMessage);
            }
            else
            {
                logger.LogInformation(
                    "Core first sync for sync run {SyncRunId} finished this slice. Posted={PostedCount}, HasChanges={HasChanges}, Completed={Completed}.",
                    context.SyncRunId,
                    firstSync.PostedCount,
                    firstSync.HasChanges,
                    firstSyncStateStore.IsCompleted(registration));
            }
        }

        if (firstSyncStateStore.IsCompleted(registration))
            _ = photoSyncOrchestrator.StartAsync(registration, customerId, cancellationToken);

        var incremental = await RunPullAckThenPushAsync(context, customerId, startedAt, cancellationToken);
        if (firstSync is { Succeeded: false } && incremental.Status == SyncRunStatus.Succeeded)
        {
            return incremental with
            {
                Status = SyncRunStatus.Failed,
                ErrorMessage = firstSync.ErrorMessage ?? "Core first sync failed.",
                FailedCount = Math.Max(incremental.FailedCount, 1),
            };
        }

        return incremental;
    }

    private async Task<SyncRunResult> RunPullAckThenPushAsync(
        TenantSyncContext context,
        Guid customerId,
        DateTimeOffset startedAt,
        CancellationToken cancellationToken)
    {
        var pullPhase = await RunPullAckAsync(context, customerId, cancellationToken);
        if (!pullPhase.ContinueToPush)
        {
            return Completed(
                context,
                startedAt,
                pullPhase.Status,
                pullPhase.ErrorMessage,
                pullPhase.CreatedCount,
                pullPhase.UpdatedCount,
                pullPhase.DeletedCount,
                pullPhase.FailedCount);
        }

        var push = await pushOrchestrator.HandleAsync(customerId, cancellationToken);
        return Combine(context, startedAt, pullPhase, push);
    }

    private async Task<PullPhaseResult> RunPullAckAsync(
        TenantSyncContext context,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var pull = await pullOrchestrator.HandleAsync(customerId, cancellationToken);

        if (!pull.Succeeded)
        {
            logger.LogWarning(
                "Clinic pull failed for sync run {SyncRunId}. {ErrorMessage}",
                context.SyncRunId,
                pull.ErrorMessage);
            return PullPhaseResult.Stop(
                SyncRunStatus.Failed,
                pull.ErrorMessage ?? "Clinic API pull failed.");
        }

        if (!pull.HasChanges || pull.Context is null)
        {
            logger.LogInformation("Clinic pull for sync run {SyncRunId} returned no changes.", context.SyncRunId);
            return PullPhaseResult.Continue(SyncRunStatus.Succeeded, null);
        }

        var pullContext = pull.Context;
        var failedCount = pullContext.Errors.Count + pullContext.Conflicts.Count;
        if (pullContext.Errors.Exists(error =>
                string.Equals(error.Code, CorePullOperatorAttribution.StampingPendingCode, StringComparison.Ordinal)))
        {
            logger.LogWarning(
                "Clinic pull for sync run {SyncRunId} left attributed operations unacked because Core apply is temporarily unavailable.",
                context.SyncRunId);
            return PullPhaseResult.Continue(
                SyncRunStatus.Failed,
                pullContext.Errors[0].Message,
                pullContext.CreatedCount,
                pullContext.UpdatedCount,
                pullContext.DeletedCount,
                failedCount);
        }

        var ack = await ackOrchestrator.HandleAsync(
            new CoreAckSyncContext
            {
                CustomerId = customerId,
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

            return PullPhaseResult.Stop(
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

        return PullPhaseResult.Continue(
            status,
            errorMessage,
            pullContext.CreatedCount,
            pullContext.UpdatedCount,
            pullContext.DeletedCount,
            failedCount);
    }

    private SyncRunResult Combine(
        TenantSyncContext context,
        DateTimeOffset startedAt,
        PullPhaseResult pull,
        CorePushSyncResult push)
    {
        if (!push.Succeeded)
        {
            logger.LogWarning(
                "Clinic push failed for sync run {SyncRunId}. {ErrorMessage}",
                context.SyncRunId,
                push.ErrorMessage);

            var pushFailedCount = push.Response?.Errors?.Count ?? (push.HasChanges ? 1 : 0);
            return Completed(
                context,
                startedAt,
                SyncRunStatus.Failed,
                push.ErrorMessage ?? pull.ErrorMessage ?? "Clinic API push failed.",
                pull.CreatedCount + (push.Response?.CreatedCount ?? 0),
                pull.UpdatedCount + (push.Response?.UpdatedCount ?? 0),
                pull.DeletedCount + (push.Response?.DeletedCount ?? 0),
                pull.FailedCount + Math.Max(pushFailedCount, 1));
        }

        logger.LogInformation(
            "Clinic push for sync run {SyncRunId} finished. Claimed={ClaimedCount}, HasChanges={HasChanges}.",
            context.SyncRunId,
            push.ClaimedCount,
            push.HasChanges);

        return Completed(
            context,
            startedAt,
            pull.Status,
            pull.ErrorMessage,
            pull.CreatedCount + (push.Response?.CreatedCount ?? 0),
            pull.UpdatedCount + (push.Response?.UpdatedCount ?? 0),
            pull.DeletedCount + (push.Response?.DeletedCount ?? 0),
            pull.FailedCount);
    }

    private TenantRegistration? FindRegistration(TenantSyncContext context)
    {
        var tenants = tenantRegistry.GetEnabledTenants();
        var exact = tenants.FirstOrDefault(tenant =>
            string.Equals(tenant.CustomerId, context.CustomerId, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        // A single on-prem install still uses the provisional id until the licensed customer id is saved.
        // A real customer id that does not match is never mapped onto that install.
        if (tenants.Count == 1
            && string.Equals(
                tenants[0].CustomerId,
                TenantRegistration.OnPremiseProvisionalCustomerId,
                StringComparison.OrdinalIgnoreCase))
        {
            return tenants[0];
        }

        return null;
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

    private sealed record PullPhaseResult(
        bool ContinueToPush,
        SyncRunStatus Status,
        string? ErrorMessage,
        int CreatedCount,
        int UpdatedCount,
        int DeletedCount,
        int FailedCount)
    {
        public static PullPhaseResult Stop(
            SyncRunStatus status,
            string? errorMessage,
            int createdCount = 0,
            int updatedCount = 0,
            int deletedCount = 0,
            int failedCount = 0) =>
            new(false, status, errorMessage, createdCount, updatedCount, deletedCount, failedCount);

        public static PullPhaseResult Continue(
            SyncRunStatus status,
            string? errorMessage,
            int createdCount = 0,
            int updatedCount = 0,
            int deletedCount = 0,
            int failedCount = 0) =>
            new(true, status, errorMessage, createdCount, updatedCount, deletedCount, failedCount);
    }
}
