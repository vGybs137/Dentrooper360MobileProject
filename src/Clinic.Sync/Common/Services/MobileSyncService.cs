using Clinic.Contracts.Common;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public sealed class MobileSyncService : IMobileSyncService
{
    public Task<ServiceResponse<MobilePullResponsePayload>> PullAsync(
        MobilePullRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken)
    {
        DateTimeOffset syncTimestamp = DateTimeOffset.UtcNow;

        var response = new MobilePullResponsePayload
        {
            Timestamp = TimeHelper.ToUnixMilliseconds(syncTimestamp),
            Changes = []
        };

        return Task.FromResult(ServiceResponse.Success(response, 200));
    }

    public Task<ServiceResponse<object?>> PushAsync(
        MobilePushRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(ServiceResponse.Success<object?>(null, 200));
    }
}
