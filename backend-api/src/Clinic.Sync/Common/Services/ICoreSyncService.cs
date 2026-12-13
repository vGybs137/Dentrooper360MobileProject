using Clinic.Contracts.Sync.Core.FirstSync;
using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Contracts.Sync.Core.Pull;
using Clinic.Contracts.Sync.Core.Push;
using Clinic.Contracts.Common;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public interface ICoreSyncService
{
    Task<ServiceResponse<CorePushResponsePayload>> PushAsync(
        CorePushRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken);

    Task<ServiceResponse<CoreFirstSyncResponsePayload>> FirstSyncAsync(
        CoreFirstSyncRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken);

    Task<ServiceResponse<CorePullResponsePayload>> PullAsync(
        CorePullRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken);

    Task<ServiceResponse<CoreAckResponsePayload>> AckAsync(
        CoreAckRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        CancellationToken cancellationToken);
}
