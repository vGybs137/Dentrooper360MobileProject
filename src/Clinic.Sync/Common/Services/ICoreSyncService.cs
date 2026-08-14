using Clinic.Contracts.Common;
using Clinic.Sync.Core.Push.Records;
using FluentValidation.Results;

namespace Clinic.Sync.Common.Services;

public interface ICoreSyncService
{
    Task<ServiceResponse<CorePushResponsePayload>> PushAsync(CorePushRequestPayload request, IEnumerable<ValidationFailure> validationWarnings, CancellationToken cancellationToken);
}
