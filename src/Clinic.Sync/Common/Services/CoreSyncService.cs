using Clinic.Contracts.Common;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Core.Push.Context;
using Clinic.Sync.Core.Push.Orchestration;
using Clinic.Sync.Core.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public sealed class CoreSyncService(
    ICorePushSyncOrchestrator corePushOrchestrator,
    ICorePushSyncUnitOfWork unitOfWork) : ICoreSyncService
{
    private readonly ICorePushSyncOrchestrator _corePushOrchestrator = corePushOrchestrator;
    private readonly ICorePushSyncUnitOfWork _unitOfWork = unitOfWork;

    public async Task<ServiceResponse<CorePushResponsePayload>> PushAsync(CorePushRequestPayload request, IEnumerable<ValidationFailure> validationWarnings, CancellationToken cancellationToken = default)
    {
        var customerId = Guid.Parse(request.CustomerId!);
        var batchId = Guid.Parse(request.BatchId!);

        var context = new CorePushSyncContext
        {
            CustomerId = customerId,
            BatchId = batchId,
            SyncTimestamp = DateTimeOffset.UtcNow,
            Changes = request.Changes ?? []
        };

        context.Results.AddValidationWarnings(validationWarnings);

        try
        {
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
            var error = new ResponseError()
            {
                Code = "CORE_SYNC_PUSH_FAILED",
                Message = exception.Message
            };

            return ServiceResponse.Fail<CorePushResponsePayload>([error], 500);
        }
    }
}
