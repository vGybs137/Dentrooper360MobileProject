using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using FluentValidation;

namespace Clinic.Application.Security.Clinics;

public sealed class SwitchClinicRequestValidator : AbstractValidator<SwitchClinicRequest>
{
    public SwitchClinicRequestValidator()
    {
        RuleFor(request => request.CustomerId)
            .NotEmpty()
            .WithErrorCode("SWITCH_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("SWITCH_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(request => request.DeviceId)
            .NotEmpty()
            .WithErrorCode("SWITCH_DEVICE_ID_REQUIRED")
            .WithMessage("device_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid!)
            .WithErrorCode("SWITCH_DEVICE_ID_INVALID")
            .WithMessage("device_id must be a valid non-empty GUID.");
    }
}
