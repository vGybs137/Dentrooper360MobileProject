using System.Text.Json;
using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Sync.Engine;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Tenant;

namespace Dentrooper360SyncService.Sync;

public sealed class ClinicPullSyncEngine(
    ClinicSettings settings,
    IClinicApiClient clinicApi,
    ISyncChangeApplicator applicator,
    ILogger<ClinicPullSyncEngine> logger) : ISyncEngine
{
    public static readonly string[] PullTables = ["persons", "patients", "appointments"];
    public const int PullLimit = 250;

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

        var pull = await clinicApi.PullAsync(
            new CorePullRequest
            {
                CustomerId = customerId.Value.ToString(),
                Tables = PullTables,
                Limit = PullLimit,
            },
            cancellationToken);

        if (!pull.Succeeded || pull.Data is null)
        {
            logger.LogWarning(
                "Clinic pull failed for sync run {SyncRunId}. {ErrorMessage}",
                context.SyncRunId,
                pull.ErrorMessage);
            return Failed(context, startedAt, pull.ErrorMessage ?? "Clinic API pull failed.");
        }

        var batch = pull.Data;
        if (batch.BatchId == Guid.Empty || !HasChanges(batch))
        {
            logger.LogInformation("Clinic pull for sync run {SyncRunId} returned no changes.", context.SyncRunId);
            return Completed(context, startedAt, SyncRunStatus.Succeeded, null);
        }

        var created = new List<CoreAckCreatedIdentity>();
        var errors = new List<CoreAckIssue>();
        var createdCount = 0;
        var updatedCount = 0;
        var deletedCount = 0;
        var failedCount = 0;

        foreach (var (table, changes) in batch.Changes)
        {
            createdCount += await ApplyRows(
                customerId.Value,
                table,
                "created",
                changes.Created,
                created,
                errors,
                cancellationToken);
            updatedCount += await ApplyRows(
                customerId.Value,
                table,
                "updated",
                changes.Updated,
                created,
                errors,
                cancellationToken);
            deletedCount += await ApplyRows(
                customerId.Value,
                table,
                "deleted",
                changes.Deleted,
                created,
                errors,
                cancellationToken);
        }

        failedCount = errors.Count;

        var ack = await clinicApi.AckAsync(
            new CoreAckRequest
            {
                CustomerId = customerId.Value.ToString(),
                BatchId = batch.BatchId.ToString(),
                Created = created,
                Errors = errors,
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
                createdCount,
                updatedCount,
                deletedCount,
                failedCount);
        }

        var status = failedCount > 0 ? SyncRunStatus.Failed : SyncRunStatus.Succeeded;
        var errorMessage = failedCount > 0 ? errors[0].Message : null;

        logger.LogInformation(
            "Clinic pull for sync run {SyncRunId} finished with status {Status}. Created={CreatedCount}, Updated={UpdatedCount}, Deleted={DeletedCount}, Failed={FailedCount}.",
            context.SyncRunId,
            status,
            createdCount,
            updatedCount,
            deletedCount,
            failedCount);

        return Completed(context, startedAt, status, errorMessage, createdCount, updatedCount, deletedCount, failedCount);
    }

    private async Task<int> ApplyRows(
        Guid customerId,
        string table,
        string operation,
        IReadOnlyList<JsonElement> rows,
        List<CoreAckCreatedIdentity> created,
        List<CoreAckIssue> errors,
        CancellationToken cancellationToken)
    {
        var applied = 0;
        foreach (var payload in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var mobileId = ReadString(payload, "mobile_id");
            var coreId = ReadString(payload, "core_id");
            ApplySyncChangeResult result;
            try
            {
                result = await applicator.ApplyAsync(
                    customerId,
                    table,
                    operation,
                    payload,
                    mobileId,
                    coreId,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "SP_ApplySyncChange failed for table {Table} operation {Operation}.",
                    table,
                    operation);
                errors.Add(new CoreAckIssue
                {
                    Table = table,
                    MobileId = mobileId,
                    CoreId = coreId,
                    Code = "APPLY_FAILED",
                    Message = exception.Message,
                });
                continue;
            }

            if (!result.Succeeded)
            {
                errors.Add(new CoreAckIssue
                {
                    Table = table,
                    MobileId = mobileId,
                    CoreId = result.CoreId ?? coreId,
                    Code = result.ErrorCode ?? "APPLY_FAILED",
                    Message = result.ErrorMessage ?? "SP_ApplySyncChange failed.",
                });
                continue;
            }

            applied++;
            if (operation == "created")
            {
                created.Add(new CoreAckCreatedIdentity
                {
                    Table = table,
                    MobileId = mobileId,
                    CoreId = result.CoreId ?? coreId ?? mobileId,
                });
            }
        }

        return applied;
    }

    private static bool HasChanges(CorePullResponse batch) =>
        batch.Changes.Values.Any(changes =>
            changes.Created.Count > 0 || changes.Updated.Count > 0 || changes.Deleted.Count > 0);

    private static string? ReadString(JsonElement payload, string name)
    {
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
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
