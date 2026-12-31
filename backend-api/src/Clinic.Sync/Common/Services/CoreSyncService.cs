using Clinic.Contracts.Sync.Core.FirstSync;
using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Contracts.Sync.Core.Pull;
using Clinic.Contracts.Sync.Core.Push;
using Clinic.Contracts.Common;
using Clinic.Sync.Common;
using Clinic.Domain.Enums;
using Microsoft.Extensions.Logging;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Ack.Context;
using Clinic.Sync.Core.Ack.Orchestration;
using Clinic.Sync.Core.FirstSync.Context;
using Clinic.Sync.Core.FirstSync.Orchestration;
using Clinic.Sync.Core.Pull.Context;
using Clinic.Sync.Core.Pull.Orchestration;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Pull.Validation;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Orchestration;
using Clinic.Sync.Core.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public sealed class CoreSyncService(
    ICorePushSyncOrchestrator corePushOrchestrator,
    ICoreFirstSyncOrchestrator coreFirstSyncOrchestrator,
    ICorePullSyncOrchestrator corePullOrchestrator,
    ICoreAckSyncOrchestrator coreAckOrchestrator,
    ICorePushSyncUnitOfWork unitOfWork,
    ILogger<CoreSyncService> logger) : ICoreSyncService
{
    private readonly ICorePushSyncOrchestrator _corePushOrchestrator = corePushOrchestrator;
    private readonly ICoreFirstSyncOrchestrator _coreFirstSyncOrchestrator = coreFirstSyncOrchestrator;
    private readonly ICorePullSyncOrchestrator _corePullOrchestrator = corePullOrchestrator;
    private readonly ICoreAckSyncOrchestrator _coreAckOrchestrator = coreAckOrchestrator;
    private readonly ICorePushSyncUnitOfWork _unitOfWork = unitOfWork;

    public async Task<ServiceResponse<CorePushResponsePayload>> PushAsync(
        CorePushRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var customerId = Guid.Parse(request.CustomerId!);
            var batchId = Guid.Parse(request.BatchId!);

            var syncTimestamp = DateTimeOffset.UtcNow;

            var context = new CorePushSyncContext
            {
                CustomerId = customerId,
                BatchId = batchId,
                SyncTimestamp = syncTimestamp,
                LastModifiedCursor = syncTimestamp,
                Changes = request.Changes ?? []
            };

            context.Results.AddValidationWarnings(validationWarnings);

            await _unitOfWork.ExecuteInTransactionAsync(
                ct => _corePushOrchestrator.HandleAsync(context, ct),
                cancellationToken);

            var response = new CorePushResponsePayload()
            {
                CustomerId = context.CustomerId,
                BatchId = context.BatchId,
                SyncTimestamp = context.SyncTimestamp,
                CreatedCount = context.Results.CreatedCount,
                UpdatedCount = context.Results.UpdatedCount,
                DeletedCount = context.Results.DeletedCount,
                Errors = context.Results.Errors,
                Warnings = context.Results.Warnings
            };

            return ServiceResponse.Success(response, 200);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Core push failed for batch {BatchId}.", request.BatchId);
            return ServiceResponse.Fail<CorePushResponsePayload>(
                [new ResponseError { Code = "CORE_SYNC_PUSH_FAILED", Message = SyncClientError.Message }],
                500);
        }
    }

    public async Task<ServiceResponse<CoreFirstSyncResponsePayload>> FirstSyncAsync(
        CoreFirstSyncRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken = default)
    {
        CoreFirstSyncContext? context = null;

        try
        {
            var customerId = Guid.Parse(request.CustomerId!);
            var batchId = Guid.Parse(request.BatchId!);
            var syncTimestamp = DateTimeOffset.UtcNow;

            context = new CoreFirstSyncContext
            {
                CustomerId = customerId,
                BatchId = batchId,
                SyncTimestamp = syncTimestamp,
                LastModifiedCursor = syncTimestamp,
                Changes = request.Changes ?? new Dictionary<string, List<System.Text.Json.JsonElement>>(StringComparer.OrdinalIgnoreCase)
            };

            context.Results.AddValidationWarnings(validationWarnings);

            if (FirstSyncBatchReceipts.TryGet(batchId, out FirstSyncBatchReceipts.FirstSyncBatchReceipt receipt))
            {
                return ServiceResponse.Success(new CoreFirstSyncResponsePayload
                {
                    CustomerId = customerId,
                    BatchId = batchId,
                    SyncTimestamp = syncTimestamp,
                    CreatedCount = receipt.CreatedCount,
                    UpdatedCount = receipt.UpdatedCount,
                    Errors = [],
                    Warnings = []
                }, 200);
            }

            await _unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    await _coreFirstSyncOrchestrator.HandleAsync(context, ct);
                    if (context.Results.Errors.Count > 0)
                        throw new SyncBatchRejectedException();
                },
                cancellationToken,
                retryOnFailure: false);

            FirstSyncBatchReceipts.Remember(
                batchId,
                context.Results.CreatedCount,
                context.Results.UpdatedCount);

            var response = new CoreFirstSyncResponsePayload
            {
                CustomerId = context.CustomerId,
                BatchId = context.BatchId,
                SyncTimestamp = context.SyncTimestamp,
                CreatedCount = context.Results.CreatedCount,
                UpdatedCount = context.Results.UpdatedCount,
                Errors = context.Results.Errors,
                Warnings = context.Results.Warnings
            };

            return ServiceResponse.Success(response, 200);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (SyncBatchRejectedException)
        {
            IReadOnlyList<ResponseError> errors = context?.Results.Errors ?? [];
            return ServiceResponse.Fail<CoreFirstSyncResponsePayload>(
                errors.Count > 0
                    ? errors
                    : [new ResponseError { Code = "CORE_SYNC_FIRST_SYNC_REJECTED", Message = SyncClientError.Message }],
                422);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Core first sync failed for customer {CustomerId} batch {BatchId}.",
                request.CustomerId,
                request.BatchId);
            return ServiceResponse.Fail<CoreFirstSyncResponsePayload>(
                [new ResponseError { Code = "CORE_SYNC_FIRST_SYNC_FAILED", Message = SyncClientError.Message }],
                500);
        }
    }

    public async Task<ServiceResponse<CorePullResponsePayload>> PullAsync(
        CorePullRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var customerId = Guid.Parse(request.CustomerId!);
            List<SyncEntityType> entityTypes = ResolveEntityTypes(request.Tables);

            var context = new CorePullSyncContext
            {
                CustomerId = customerId,
                SyncTimestamp = DateTimeOffset.UtcNow,
                Limit = request.Limit ?? CorePullRequestPayloadValidator.DefaultLimit,
                RequestedEntityTypes = entityTypes
            };

            context.Results.AddValidationWarnings(validationWarnings);

            await _unitOfWork.ExecuteInTransactionAsync(
                ct => _corePullOrchestrator.HandleAsync(context, ct),
                cancellationToken);

            var response = new CorePullResponsePayload
            {
                CustomerId = context.CustomerId,
                BatchId = context.BatchId,
                SyncTimestamp = context.SyncTimestamp,
                Changes = context.Changes,
                CreatedCount = context.Results.CreatedCount,
                UpdatedCount = context.Results.UpdatedCount,
                DeletedCount = context.Results.DeletedCount,
                Errors = context.Results.Errors,
                Warnings = context.Results.Warnings
            };

            return ServiceResponse.Success(response, 200);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Core pull failed for customer {CustomerId}.", request.CustomerId);
            return ServiceResponse.Fail<CorePullResponsePayload>(
                [new ResponseError { Code = "CORE_SYNC_PULL_FAILED", Message = SyncClientError.Message }],
                500);
        }
    }

    public async Task<ServiceResponse<CoreAckResponsePayload>> AckAsync(
        CoreAckRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken = default)
    {
        CoreAckSyncContext? context = null;

        try
        {
            context = new CoreAckSyncContext
            {
                CustomerId = Guid.Parse(request.CustomerId!),
                BatchId = Guid.Parse(request.BatchId!),
                SyncTimestamp = DateTimeOffset.UtcNow,
                Created = request.Created ?? [],
                Errors = request.Errors ?? [],
                Conflicts = request.Conflicts ?? []
            };

            context.Results.AddValidationWarnings(validationWarnings);

            await _unitOfWork.ExecuteInTransactionAsync(
                ct => _coreAckOrchestrator.HandleAsync(context, ct),
                cancellationToken);

            if (context.Results.Errors.Any(error =>
                    error.Code is "ACK_BATCH_NOT_FOUND"
                        or "ACK_OPERATION_ID_REQUIRED"
                        or "ACK_OPERATION_FORGED"
                        or "ACK_OPERATION_MISMATCH"
                        or "ACK_OPERATION_AMBIGUOUS"))
            {
                return ServiceResponse.Fail<CoreAckResponsePayload>(context.Results.Errors, 422);
            }

            var response = new CoreAckResponsePayload
            {
                CustomerId = context!.CustomerId,
                BatchId = context.BatchId,
                SyncTimestamp = context.SyncTimestamp,
                AckedCount = context.AckedCount,
                CreatedCount = context.CreatedCount,
                ErrorCount = context.ErrorCount,
                ConflictCount = context.ConflictCount,
                Errors = context.Results.Errors,
                Warnings = context.Results.Warnings
            };

            return ServiceResponse.Success(response, 200);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (SyncBatchRejectedException)
        {
            IReadOnlyList<ResponseError> errors = context?.Results.Errors ?? [];
            return ServiceResponse.Fail<CoreAckResponsePayload>(
                errors.Count > 0
                    ? errors
                    : [new ResponseError { Code = "CORE_SYNC_ACK_REJECTED", Message = SyncClientError.Message }],
                422);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Core ack failed for batch {BatchId}.", request.BatchId);
            return ServiceResponse.Fail<CoreAckResponsePayload>(
                [new ResponseError { Code = "CORE_SYNC_ACK_FAILED", Message = SyncClientError.Message }],
                500);
        }
    }

    private static List<SyncEntityType> ResolveEntityTypes(List<string>? tables)
    {
        if (tables is null || tables.Count == 0)
            return [.. CorePullTableMap.AllEntityTypes];

        HashSet<SyncEntityType> types = [];

        foreach (string table in tables)
        {
            if (CorePullTableMap.TryGetEntityType(table, out SyncEntityType entityType))
                types.Add(entityType);
        }

        return [.. CorePullTableMap.AllEntityTypes.Where(types.Contains)];
    }
}
