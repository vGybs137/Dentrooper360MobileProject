using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using FluentValidation;

namespace Clinic.Application.Security.Sessions;

public sealed class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator()
    {
        RuleFor(request => request.RefreshToken)
            .NotEmpty()
            .WithErrorCode("AUTH_REFRESH_TOKEN_REQUIRED")
            .WithMessage("refresh_token is required.");

        RuleFor(request => request.DeviceId)
            .Must(value => value is null || GuidValidator.BeValidNonEmptyGuid(value))
            .WithErrorCode("AUTH_DEVICE_ID_INVALID")
            .WithMessage("device_id must be a valid non-empty GUID when provided.");
    }
}
