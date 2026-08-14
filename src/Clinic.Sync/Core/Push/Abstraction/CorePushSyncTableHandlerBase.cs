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
    private readonly int FlushSize = 250;
    private readonly IValidator<TPayload> _validator = validator;
    private readonly ICorePushSyncTableRepository<TSyncEntity> _repository = repository;
    private readonly JsonSerializerOptions JsonOptions = new()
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

        records.AddRange(await ReadPayloadAsync(
            changes.Created,
            context,
            SyncEntityOperation.Created,
            cancellationToken));

        records.AddRange(await ReadPayloadAsync(
            changes.Updated,
            context,
            SyncEntityOperation.Updated,
            cancellationToken));

        records.AddRange(await ReadPayloadAsync(
            changes.Deleted,
            context,
            SyncEntityOperation.Deleted,
            cancellationToken));

        if (records.Count == 0)
            return;

        List<CorePushSyncOperationRecord<TPayload>> processableRecords = GetProcessableRecords(records, context);

        if (processableRecords.Count == 0)
            return;

        List<TSyncEntity> syncEntities = [];

        foreach (var record in processableRecords)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await ApplyAsync(
                    record,
                    syncEntities,
                    context);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                string coreId = StringNormalizer.Normalize(record.Payload.CoreId!);

                context.Results.AddError(new ResponseError
                {
                    Code = "CORE_PUSH_ROW_PROCESSING_FAILED",
                    Message = $"{TableName} with core_id '{coreId}' failed: {exception.Message}"
                });
            }

            if (syncEntities.Count > FlushSize)
            {
                await PersistAndCleanAsync(
                    context,
                    syncEntities,
                    cancellationToken);
            }
        }

        await PersistAndCleanAsync(
            context,
            syncEntities,
            cancellationToken);
    }

    protected abstract TSyncEntity MapCreateOrUpdate(
        CorePushSyncContext context,
        TPayload record,
        SyncEntityOperation operation);

    protected abstract TSyncEntity MapDelete(
        CorePushSyncContext context,
        TPayload record);

    private Task ApplyAsync(
        CorePushSyncOperationRecord<TPayload> record,
        List<TSyncEntity> syncEntities,
        CorePushSyncContext context)
    {
        TSyncEntity syncEntity = record.Operation == SyncEntityOperation.Deleted
            ? MapDelete(context, record.Payload)
            : MapCreateOrUpdate(context, record.Payload, record.Operation);

        CopyAudit(syncEntity, record.Payload);
        syncEntities.Add(syncEntity);
        return Task.CompletedTask;
    }

    private async Task PersistAndCleanAsync(CorePushSyncContext context, List<TSyncEntity> syncEntities, CancellationToken cancellationToken = default)
    {
        if (syncEntities.Count == 0)
            return;

        List<TSyncEntity> entitiesToPersist = [.. syncEntities];

        await _repository.ApplyAsync(
            context,
            entitiesToPersist,
            cancellationToken);

        syncEntities.Clear();
    }

    private async Task<List<CorePushSyncOperationRecord<TPayload>>> ReadPayloadAsync(List<JsonElement>? records, CorePushSyncContext context, SyncEntityOperation operation, CancellationToken cancellationToken = default)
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

            ValidationResult validationResult = await _validator.ValidateAsync(
                operationRecord.Payload,
                options => options.IncludeRuleSets(ruleSet),
                cancellationToken);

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

    private CorePushSyncOperationRecord<TPayload>? DeserializePayload(JsonElement record, CorePushSyncContext context, SyncEntityOperation operation, int index)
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

    private List<CorePushSyncOperationRecord<TPayload>> GetProcessableRecords(List<CorePushSyncOperationRecord<TPayload>> records, CorePushSyncContext context)
    {
        var recordsWithCoreIds = records
            .Where(record => TryGetNormalizedCoreId(record.Payload, out var _))
            .GroupBy(
                record => record.Payload.CoreId,
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        var processableRecords = new List<CorePushSyncOperationRecord<TPayload>>();

        foreach (var group in recordsWithCoreIds)
        {
            var duplicateCoreIds = group.ToList();

            if (duplicateCoreIds.Count == 1)
            {
                processableRecords.Add(duplicateCoreIds[0]);
                continue;
            }

            context.Results.AddError(new ResponseError
            {
                Code = "CORE_PUSH_DUPLICATE_CORE_ID",
                Message = $"{TableName} core_id '{group.Key}' appears more than once in the same batch. " + "The record with the highest-priority operation will be processed."
            });

            var selectedRecord = duplicateCoreIds
                .OrderByDescending(GetOperationPriority)
                .First();

            processableRecords.Add(selectedRecord);
        }

        return processableRecords;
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

    private static bool TryGetNormalizedCoreId(TPayload record, out string? coreId)
    {
        coreId = StringNormalizer.Normalize(record.CoreId!);

        return !string.IsNullOrWhiteSpace(coreId);
    }
}
