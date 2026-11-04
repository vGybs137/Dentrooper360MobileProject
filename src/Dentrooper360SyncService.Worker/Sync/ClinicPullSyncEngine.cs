using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Sync.Core.Ack.Context;
using Dentrooper360SyncService.Sync.Core.Ack.Orchestration;
using Dentrooper360SyncService.Sync.Core.Pull.Orchestration;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Sync.Tenant;
using Dentrooper360SyncService.Tenant;

namespace Dentrooper360SyncService.Sync;

public sealed class ClinicPullSyncEngine(
    ITenantRegistry tenantRegistry,
    ITenantClinicSettingsResolver clinicSettingsResolver,
    ITenantCoreDatabaseFactory databaseFactory,
    ITenantAuthSessionProvider authSessionProvider,
    ITenantRuntimeAccessor runtimeAccessor,
    ICorePullSyncOrchestrator pullOrchestrator,
    ICoreAckSyncOrchestrator ackOrchestrator,
    ILogger<ClinicPullSyncEngine> logger) : ISyncEngine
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

        if (!authSession.HasSession)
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
        }

        using (runtimeAccessor.Begin(new TenantRuntime(registration, clinic, database, authSession)))
        {
            return await RunPullAckAsync(context, customerId.Value, startedAt, cancellationToken);
        }
    }

    private async Task<SyncRunResult> RunPullAckAsync(
        TenantSyncContext context,
        Guid customerId,
        DateTimeOffset startedAt,
        CancellationToken cancellationToken)
    {
        var pull = await pullOrchestrator.HandleAsync(customerId, cancellationToken);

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

    private TenantRegistration? FindRegistration(TenantSyncContext context)
    {
        var tenants = tenantRegistry.GetEnabledTenants();
        var exact = tenants.FirstOrDefault(tenant =>
            string.Equals(tenant.CustomerId, context.CustomerId, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        // On-premise provisional registry ids are overlaid with the licensed customer id at schedule time.
        return tenants.Count == 1 ? tenants[0] : null;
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
