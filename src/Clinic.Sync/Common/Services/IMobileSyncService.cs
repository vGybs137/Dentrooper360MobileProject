using System.Security.Claims;
using Clinic.Contracts.Common;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public interface IMobileSyncService
{
    Task<ServiceResponse<MobilePullResponsePayload>> PullAsync(
        MobilePullRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        ClaimsPrincipal? principal,
        CancellationToken cancellationToken);

    Task<ServiceResponse<object?>> PushAsync(
        MobilePushRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        ClaimsPrincipal? principal,
        CancellationToken cancellationToken);
}
