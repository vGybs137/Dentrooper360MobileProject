using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using FluentValidation;

namespace Clinic.Application.Security.Authentication;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.CustomerId)
            .NotEmpty()
            .WithErrorCode("AUTH_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("AUTH_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(request => request.Username)
            .NotEmpty()
            .WithErrorCode("AUTH_USERNAME_REQUIRED")
            .WithMessage("username is required.")
            .MaximumLength(15)
            .WithErrorCode("AUTH_USERNAME_INVALID")
            .WithMessage("username must be at most 15 characters.");

        RuleFor(request => request.Password)
            .NotEmpty()
            .WithErrorCode("AUTH_PASSWORD_REQUIRED")
            .WithMessage("password is required.");

        RuleFor(request => request.DeviceId)
            .Must(value => value is null || GuidValidator.BeValidNonEmptyGuid(value))
            .WithErrorCode("AUTH_DEVICE_ID_INVALID")
            .WithMessage("device_id must be a valid non-empty GUID when provided.");
    }
}
