using System.Text.Json;
using Clinic.Application.Normalization;
using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Records;
using FluentValidation;
using FluentValidation.Results;

namespace Clinic.Sync.Core.Push.Abstraction;

public abstract class CorePushSyncTableHandlerBase<TPayload, TSyncEntity>(
    IValidator<TPayload> validator,
    ICorePushSyncTableRepository<TSyncEntity> repository) : ICorePushSyncTableHandler
    where TPayload : class, ICorePushSyncTablePayload
{
    /// <summary>Incremental push claims at most this many rows, so one push request is one flush.</summary>
    public const int IncrementalFlushSize = 250;

    /// <summary>
    /// First-sync bulk flush. Measured at 2,000 wide rows on SQL Server; also the ceiling of EF Contains lookups.
    /// </summary>
    public const int FirstSyncFlushSize = 2000;

    private readonly IValidator<TPayload> _validator = validator;
    private readonly ICorePushSyncTableRepository<TSyncEntity> _repository = repository;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public abstract string TableName { get; }

    public async Task ProcessAsync(CorePushSyncContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.Changes.TryGetValue(TableName, out var changes))
            return;

        int expectedRecordsCount =
            (changes.Created?.Count ?? 0) +
            (changes.Updated?.Count ?? 0) +
            (changes.Deleted?.Count ?? 0);

        List<CorePushSyncOperationRecord<TPayload>> records = new(expectedRecordsCount);

        records.AddRange(ReadPayload(
            changes.Created,
            context,
            SyncEntityOperation.Created,
            cancellationToken));

        records.AddRange(ReadPayload(
            changes.Updated,
            context,
            SyncEntityOperation.Updated,
            cancellationToken));

        records.AddRange(ReadPayload(
            changes.Deleted,
            context,
            SyncEntityOperation.Deleted,
            cancellationToken));

        if (records.Count == 0)
            return;

        List<CorePushSyncOperationRecord<TPayload>> processableRecords = GetProcessableRecords(records, context);

        if (processableRecords.Count == 0)
            return;

        int flushSize = context.PreferBulkPersist ? FirstSyncFlushSize : IncrementalFlushSize;
        List<TSyncEntity> syncEntities = new(Math.Min(processableRecords.Count, flushSize));

        foreach (var record in processableRecords)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                Apply(record, syncEntities, context);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_ROW_PROCESSING_FAILED",
                    Message = $"{TableName} failed: {exception.Message}"
                });
            }

            if (syncEntities.Count >= flushSize)
            {
                await PersistAndCleanAsync(context, syncEntities, cancellationToken);
            }
        }

        await PersistAndCleanAsync(context, syncEntities, cancellationToken);
    }

    protected abstract TSyncEntity MapCreateOrUpdate(
        CorePushSyncContext context,
        TPayload record,
        SyncEntityOperation operation);

    protected abstract TSyncEntity MapDelete(
        CorePushSyncContext context,
        TPayload record);

    private void Apply(
        CorePushSyncOperationRecord<TPayload> record,
        List<TSyncEntity> syncEntities,
        CorePushSyncContext context)
    {
        TSyncEntity syncEntity = record.Operation == SyncEntityOperation.Deleted
            ? MapDelete(context, record.Payload)
            : MapCreateOrUpdate(context, record.Payload, record.Operation);

        CopyAudit(syncEntity, record.Payload);
        syncEntities.Add(syncEntity);
    }

    private async Task PersistAndCleanAsync(
        CorePushSyncContext context,
        List<TSyncEntity> syncEntities,
        CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        await _repository.ApplyAsync(context, syncEntities, cancellationToken);
        syncEntities.Clear();
    }

    private List<CorePushSyncOperationRecord<TPayload>> ReadPayload(
        List<JsonElement>? records,
        CorePushSyncContext context,
        SyncEntityOperation operation,
        CancellationToken cancellationToken = default)
    {
        if (records is null || records.Count == 0)
            return [];

        string ruleSet = operation == SyncEntityOperation.Deleted
            ? "delete"
            : "create_or_update";

        List<CorePushSyncOperationRecord<TPayload>> operationRecords = new(records.Count);

        for (int index = 0; index < records.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            CorePushSyncOperationRecord<TPayload>? operationRecord = DeserializePayload(
                records[index],
                context,
                operation,
                index);

            if (operationRecord is null)
                continue;

            ValidationResult validationResult = _validator.Validate(
                operationRecord.Payload,
                options => options.IncludeRuleSets(ruleSet));

            if (!validationResult.IsValid)
            {
                foreach (ValidationFailure error in validationResult.Errors)
                {
                    context.Results.AddError(new ResponseError
                    {
                        Code = string.IsNullOrWhiteSpace(error.ErrorCode)
                            ? "PAYLOAD_INVALID"
                            : error.ErrorCode,
                        Message = $"{TableName} {FormatLocation(operation, index)}: {error.ErrorMessage}"
                    });
                }

                continue;
            }

            operationRecords.Add(operationRecord);
        }

        return operationRecords;
    }

    private CorePushSyncOperationRecord<TPayload>? DeserializePayload(
        JsonElement record,
        CorePushSyncContext context,
        SyncEntityOperation operation,
        int index)
    {
        try
        {
            TPayload? payload = record.Deserialize<TPayload>(JsonOptions);

            if (payload is null)
            {
                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_SYNC_PAYLOAD_EMPTY",
                    Message = $"{TableName} at index {FormatLocation(operation, index)} is empty"
                });

                return default;
            }

            return new CorePushSyncOperationRecord<TPayload>
            {
                Operation = operation,
                Payload = payload
            };
        }
        catch (JsonException exception)
        {
            context.Results.AddError(new ResponseError
            {
                Code = "DESERIALIZATION_FAILED",
                Message = $"{TableName} at index {FormatLocation(operation, index)} could not be deserialized: {exception.Message}"
            });

            return default;
        }
        catch (NotSupportedException exception)
        {
            context.Results.AddError(new ResponseError
            {
                Code = "DESERIALIZATION_FAILED",
                Message = $"{TableName} at index {FormatLocation(operation, index)} uses an unsupported JSON shape: {exception.Message}"
            });

            return default;
        }
    }

    private List<CorePushSyncOperationRecord<TPayload>> GetProcessableRecords(
        List<CorePushSyncOperationRecord<TPayload>> records,
        CorePushSyncContext context)
    {
        Dictionary<string, CorePushSyncOperationRecord<TPayload>> selected = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> duplicateReported = new(StringComparer.OrdinalIgnoreCase);

        foreach (CorePushSyncOperationRecord<TPayload> record in records)
        {
            if (!TryGetBatchIdentityKey(context, record.Payload, out string? identityKey) || identityKey is null)
                continue;

            if (!selected.TryGetValue(identityKey, out CorePushSyncOperationRecord<TPayload>? existing))
            {
                selected[identityKey] = record;
                continue;
            }

            if (duplicateReported.Add(identityKey))
            {
                context.Results.AddWarning(new ResponseError
                {
                    Code = "CORE_PUSH_DUPLICATE_CORE_ID",
                    Message = $"{TableName} identity '{identityKey}' appears more than once in the same batch. " +
                              "The record with the highest-priority operation will be processed."
                });
            }

            if (GetOperationPriority(record) > GetOperationPriority(existing))
                selected[identityKey] = record;
        }

        return [.. selected.Values];
    }

    private static int GetOperationPriority(CorePushSyncOperationRecord<TPayload> record)
    {
        return record.Operation switch
        {
            SyncEntityOperation.Deleted => 3,
            SyncEntityOperation.Updated => 2,
            SyncEntityOperation.Created => 1,
            _ => 0
        };
    }

    private static string FormatLocation(SyncEntityOperation operation, int index)
    {
        return $"{operation.ToString().ToLowerInvariant()}[{index}]";
    }

    private static void CopyAudit(TSyncEntity syncEntity, TPayload payload)
    {
        if (syncEntity is not ICorePushAuditableSyncEntity auditable)
            return;

        auditable.CreatedAt = payload.CreatedAt;
        auditable.UpdatedAt = payload.UpdatedAt;
        auditable.DeletedAt = payload.DeletedAt;
    }

    protected virtual bool TryGetBatchIdentityKey(
        CorePushSyncContext context,
        TPayload payload,
        out string? identityKey) =>
        TryGetNormalizedCoreId(payload, out identityKey);

    private static bool TryGetNormalizedCoreId(TPayload record, out string? coreId)
    {
        coreId = StringNormalizer.Normalize(record.CoreId!);

        return !string.IsNullOrWhiteSpace(coreId);
    }
}
