using Clinic.Contracts.Common;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Services;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Orchestration;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Push;
using Clinic.Sync.Mobile.Push.Context;
using Clinic.Sync.Mobile.Push.Orchestration;
using Clinic.Sync.Mobile.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public sealed class MobileSyncService(
    IMobilePullSyncOrchestrator mobilePullOrchestrator,
    IMobilePushSyncOrchestrator mobilePushOrchestrator,
    ICorePushSyncUnitOfWork unitOfWork) : IMobileSyncService
{
    private readonly IMobilePullSyncOrchestrator _mobilePullOrchestrator = mobilePullOrchestrator;
    private readonly IMobilePushSyncOrchestrator _mobilePushOrchestrator = mobilePushOrchestrator;
    private readonly ICorePushSyncUnitOfWork _unitOfWork = unitOfWork;

    public async Task<ServiceResponse<MobilePullResponsePayload>> PullAsync(
        MobilePullRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken)
    {
        var customerId = Guid.Parse(request.CustomerId!);
        var context = new MobilePullSyncContext
        {
            CustomerId = customerId,
            LastPulledSince = TimeHelper.FromLastPulledAt(request.LastPulledAt),
            SchemaVersion = request.SchemaVersion,
            Migration = MobilePullMigrationResolver.Resolve(request.Migration, request.SchemaVersion)
        };

        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    context.SnapshotTimestamp = DateTimeOffset.UtcNow;
                    await _mobilePullOrchestrator.HandleAsync(context, ct);
                },
                cancellationToken);

            var response = new MobilePullResponsePayload
            {
                Timestamp = TimeHelper.ToUnixMilliseconds(context.SnapshotTimestamp),
                Changes = context.Changes
            };

            return ServiceResponse.Success(response, 200);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return ServiceResponse.Fail<MobilePullResponsePayload>(
                [new ResponseError { Code = "MOBILE_SYNC_PULL_FAILED", Message = exception.Message }],
                500);
        }
    }

    public async Task<ServiceResponse<object?>> PushAsync(
        MobilePushRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken)
    {
        var customerId = Guid.Parse(request.CustomerId!);
        var context = new MobilePushSyncContext
        {
            CustomerId = customerId,
            LastPulledSince = TimeHelper.FromLastPulledAt(request.LastPulledAt),
            Changes = request.Changes ?? []
        };

        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    context.SyncTimestamp = DateTimeOffset.UtcNow;
                    context.LastModifiedCursor = context.SyncTimestamp;
                    await _mobilePushOrchestrator.HandleAsync(context, ct);
                },
                cancellationToken);

            return ServiceResponse.Success<object?>(null, 200);
        }
        catch (MobilePushConflictException conflict)
        {
            return ServiceResponse.Fail<object?>(
                [new ResponseError
                {
                    Code = "MOBILE_SYNC_PUSH_CONFLICT",
                    Message = conflict.Message
                }],
                409);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return ServiceResponse.Fail<object?>(
                [new ResponseError { Code = "MOBILE_SYNC_PUSH_FAILED", Message = exception.Message }],
                500);
        }
    }
}
