using System.Globalization;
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

        if (batch.Changes.TryGetValue("persons", out var persons))
        {
            var applied = await ApplyPersonBatch(customerId.Value, "persons", persons, created, errors, cancellationToken);
            createdCount += applied.Created;
            updatedCount += applied.Updated;
            deletedCount += applied.Deleted;
        }

        if (batch.Changes.TryGetValue("patients", out var patients))
        {
            createdCount += await ApplyRows(customerId.Value, "patients", "created", patients.Created, created, errors, cancellationToken);
            updatedCount += await ApplyRows(customerId.Value, "patients", "updated", patients.Updated, created, errors, cancellationToken);
            deletedCount += await ApplyRows(customerId.Value, "patients", "deleted", patients.Deleted, created, errors, cancellationToken);
        }

        if (batch.Changes.TryGetValue("appointments", out var appointments))
        {
            createdCount += await ApplyRows(customerId.Value, "appointments", "created", appointments.Created, created, errors, cancellationToken);
            updatedCount += await ApplyRows(customerId.Value, "appointments", "updated", appointments.Updated, created, errors, cancellationToken);
            deletedCount += await ApplyRows(customerId.Value, "appointments", "deleted", appointments.Deleted, created, errors, cancellationToken);
        }

        foreach (var (table, changes) in batch.Changes)
        {
            if (string.Equals(table, "persons", StringComparison.OrdinalIgnoreCase)
                || string.Equals(table, "patients", StringComparison.OrdinalIgnoreCase)
                || string.Equals(table, "appointments", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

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

    private async Task<(int Created, int Updated, int Deleted)> ApplyPersonBatch(
        Guid customerId,
        string table,
        SyncTableChanges changes,
        List<CoreAckCreatedIdentity> created,
        List<CoreAckIssue> errors,
        CancellationToken cancellationToken)
    {
        var preparation = PersonSyncBatch.Prepare(changes);
        foreach (var rejection in preparation.Rejections)
        {
            errors.Add(new CoreAckIssue
            {
                Table = table,
                MobileId = rejection.MobileId,
                CoreId = rejection.CoreId,
                Code = rejection.Code,
                Message = rejection.Message,
            });
        }

        if (preparation.Rows.Count == 0)
        {
            return (0, 0, 0);
        }

        IReadOnlyList<PersonSyncApplyResult> results;
        try
        {
            results = await applicator.ApplyPersonsAsync(customerId, preparation.Rows, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "SP_ApplyPersonSync_V3 failed for table {Table}.", table);
            foreach (var row in preparation.Rows)
            {
                errors.Add(new CoreAckIssue
                {
                    Table = table,
                    MobileId = row.MobileId,
                    CoreId = row.CoreId,
                    Code = "APPLY_FAILED",
                    Message = exception.Message,
                });
            }

            return (0, 0, 0);
        }

        var returned = new HashSet<string>(StringComparer.Ordinal);
        var originalMobileIds = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in preparation.Rows)
        {
            originalMobileIds.TryAdd(ResultKey(row.Operation, row.MobileId), row.MobileId);
        }
        var createdCount = 0;
        var updatedCount = 0;
        var deletedCount = 0;
        foreach (var result in results)
        {
            var key = ResultKey(result.Operation, result.MobileId);
            returned.Add(key);
            var mobileId = originalMobileIds.TryGetValue(key, out var original) ? original : result.MobileId;
            if (!result.Succeeded)
            {
                if (IsDeferred(result.ErrorCode))
                {
                    logger.LogWarning(
                        "Person {MobileId} was deferred ({ErrorCode}) and was not acknowledged.",
                        mobileId,
                        result.ErrorCode);
                    continue;
                }

                errors.Add(new CoreAckIssue
                {
                    Table = table,
                    MobileId = mobileId,
                    CoreId = result.CoreId,
                    Code = result.ErrorCode ?? "APPLY_FAILED",
                    Message = result.ErrorMessage ?? "SP_ApplyPersonSync_V3 failed.",
                });
                continue;
            }

            switch (result.Operation)
            {
                case PersonSyncBatch.Create:
                    if (!IsNumericCoreId(result.CoreId))
                    {
                        errors.Add(new CoreAckIssue
                        {
                            Table = table,
                            MobileId = mobileId,
                            CoreId = result.CoreId,
                            Code = "APPLY_FAILED",
                            Message = "SP_ApplyPersonSync_V3 did not return a positive integer CoreId.",
                        });
                        break;
                    }

                    createdCount++;
                    created.Add(new CoreAckCreatedIdentity
                    {
                        Table = table,
                        MobileId = mobileId,
                        CoreId = result.CoreId,
                    });
                    break;
                case PersonSyncBatch.Update:
                    updatedCount++;
                    break;
                case PersonSyncBatch.Delete:
                    deletedCount++;
                    break;
                default:
                    errors.Add(new CoreAckIssue
                    {
                        Table = table,
                        MobileId = mobileId,
                        CoreId = result.CoreId,
                        Code = "APPLY_FAILED",
                        Message = "SP_ApplyPersonSync_V3 returned an unknown operation.",
                    });
                    break;
            }
        }

        foreach (var row in preparation.Rows)
        {
            if (returned.Contains(ResultKey(row.Operation, row.MobileId)))
            {
                continue;
            }

            errors.Add(new CoreAckIssue
            {
                Table = table,
                MobileId = row.MobileId,
                CoreId = row.CoreId,
                Code = "APPLY_FAILED",
                Message = "SP_ApplyPersonSync_V3 did not return a result for the person row.",
            });
        }

        return (createdCount, updatedCount, deletedCount);
    }

    private static string ResultKey(byte operation, string mobileId) =>
        operation + "\u001f" + NormalizeMobileId(mobileId);

    private static string NormalizeMobileId(string mobileId) =>
        Guid.TryParse(mobileId, out var guid) ? guid.ToString("D") : mobileId;

    private static bool IsDeferred(string? errorCode) =>
        errorCode is "PERSON_NOT_READY" or "PATIENT_NOT_READY" or "MAPPING_NOT_FOUND" or "RETRYABLE_LOCK" or "DEADLOCK";

    private static bool IsAppointmentReferenceFailure(string? errorCode) =>
        errorCode is "LOCATION_REQUIRED" or "LOCATION_NOT_FOUND" or "PROVIDER_REQUIRED" or "PROVIDER_NOT_FOUND" or "INVALID_CORE_REFERENCE";

    private static bool IsNumericCoreId(string? coreId) =>
        int.TryParse(coreId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0;

    private static string ProcedureName(string table)
    {
        if (string.Equals(table, "patients", StringComparison.OrdinalIgnoreCase))
        {
            return "SP_ApplyPatientSync_V3";
        }

        if (string.Equals(table, "appointments", StringComparison.OrdinalIgnoreCase))
        {
            return "SP_ApplyAppointmentSync_V3";
        }

        return "SP_ApplySyncChange";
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
                    "{Procedure} failed for table {Table} operation {Operation}.",
                    ProcedureName(table),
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
                if (IsDeferred(result.ErrorCode))
                {
                    logger.LogWarning(
                        "{Table} {MobileId} was deferred ({ErrorCode}) and was not acknowledged.",
                        table,
                        mobileId,
                        result.ErrorCode);
                    continue;
                }

                if (string.Equals(table, "appointments", StringComparison.OrdinalIgnoreCase)
                    && IsAppointmentReferenceFailure(result.ErrorCode))
                {
                    logger.LogWarning(
                        "Appointment {MobileId} reference failed ({ErrorCode}). LocationId={LocationId}, ProviderId={ProviderId}. {ErrorMessage}",
                        mobileId,
                        result.ErrorCode,
                        ReadString(payload, "location_id"),
                        ReadString(payload, "provider_id"),
                        result.ErrorMessage);
                }

                errors.Add(new CoreAckIssue
                {
                    Table = table,
                    MobileId = mobileId,
                    CoreId = result.CoreId ?? coreId,
                    Code = result.ErrorCode ?? "APPLY_FAILED",
                    Message = result.ErrorMessage ?? ProcedureName(table) + " failed.",
                });
                continue;
            }

            var requiresNumericCoreId = string.Equals(table, "patients", StringComparison.OrdinalIgnoreCase)
                || string.Equals(table, "appointments", StringComparison.OrdinalIgnoreCase);
            if (operation == "created" && requiresNumericCoreId && !IsNumericCoreId(result.CoreId))
            {
                errors.Add(new CoreAckIssue
                {
                    Table = table,
                    MobileId = mobileId,
                    CoreId = result.CoreId,
                    Code = "APPLY_FAILED",
                    Message = ProcedureName(table) + " did not return a positive integer CoreId.",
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
                    CoreId = requiresNumericCoreId ? result.CoreId : result.CoreId ?? coreId ?? mobileId,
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
