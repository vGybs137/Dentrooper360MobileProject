using Clinic.Contracts.Common;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Common.Services;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Orchestration;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public sealed class MobileSyncService(
    IMobilePullSyncOrchestrator mobilePullOrchestrator,
    ICorePushSyncUnitOfWork unitOfWork) : IMobileSyncService
{
    private readonly IMobilePullSyncOrchestrator _mobilePullOrchestrator = mobilePullOrchestrator;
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
            LastPulledSince = TimeHelper.FromLastPulledAt(request.LastPulledAt)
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

    public Task<ServiceResponse<object?>> PushAsync(
        MobilePushRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(ServiceResponse.Success<object?>(null, 200));
    }
}
