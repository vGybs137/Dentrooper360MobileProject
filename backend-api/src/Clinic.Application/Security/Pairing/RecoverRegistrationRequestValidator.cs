using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using FluentValidation;

namespace Clinic.Application.Security.Pairing;

public sealed class RecoverRegistrationRequestValidator : AbstractValidator<RecoverRegistrationRequest>
{
    public RecoverRegistrationRequestValidator()
    {
        RuleFor(request => request.CustomerId)
            .NotEmpty()
            .WithErrorCode("RECOVER_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("RECOVER_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(request => request.DeviceId)
            .NotEmpty()
            .WithErrorCode("RECOVER_DEVICE_ID_REQUIRED")
            .WithMessage("device_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid!)
            .WithErrorCode("RECOVER_DEVICE_ID_INVALID")
            .WithMessage("device_id must be a valid non-empty GUID.");

        RuleFor(request => request.RecoveryToken)
            .NotEmpty()
            .WithErrorCode("RECOVERY_TOKEN_REQUIRED")
            .WithMessage("recovery_token is required.");
    }
}
