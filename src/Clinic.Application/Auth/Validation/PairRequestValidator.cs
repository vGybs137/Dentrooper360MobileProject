using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using FluentValidation;

namespace Clinic.Application.Auth.Validation;

public sealed class PairRequestValidator : AbstractValidator<PairRequest>
{
    public PairRequestValidator()
    {
        When(
            request => !string.IsNullOrWhiteSpace(request.CustomerId),
            () =>
            {
                RuleFor(request => request.CustomerId)
                    .Must(GuidValidator.BeValidNonEmptyGuid)
                    .WithErrorCode("AUTH_CUSTOMER_ID_INVALID")
                    .WithMessage("customer_id must be a valid non-empty GUID.");
            });

        RuleFor(request => request.ProductId)
            .NotEmpty()
            .WithErrorCode("AUTH_PRODUCT_ID_REQUIRED")
            .WithMessage("product_id is required.")
            .MaximumLength(100)
            .WithErrorCode("AUTH_PRODUCT_ID_INVALID")
            .WithMessage("product_id must be at most 100 characters.");

        RuleFor(request => request.DeviceId)
            .NotEmpty()
            .WithErrorCode("AUTH_DEVICE_ID_REQUIRED")
            .WithMessage("device_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("AUTH_DEVICE_ID_INVALID")
            .WithMessage("device_id must be a valid non-empty GUID.");

        RuleFor(request => request.DeviceName)
            .NotEmpty()
            .WithErrorCode("AUTH_DEVICE_NAME_REQUIRED")
            .WithMessage("device_name is required.")
            .MaximumLength(100)
            .WithErrorCode("AUTH_DEVICE_NAME_INVALID")
            .WithMessage("device_name must be at most 100 characters.");

        RuleFor(request => request.Platform)
            .NotEmpty()
            .WithErrorCode("AUTH_PLATFORM_REQUIRED")
            .WithMessage("platform is required.")
            .MaximumLength(50)
            .WithErrorCode("AUTH_PLATFORM_INVALID")
            .WithMessage("platform must be at most 50 characters.");

        RuleFor(request => request.Version)
            .NotEmpty()
            .WithErrorCode("AUTH_VERSION_REQUIRED")
            .WithMessage("version is required.")
            .MaximumLength(50)
            .WithErrorCode("AUTH_VERSION_INVALID")
            .WithMessage("version must be at most 50 characters.");

        RuleFor(request => request.XApiKey)
            .NotEmpty()
            .WithErrorCode("AUTH_API_KEY_REQUIRED")
            .WithMessage("x_api_key is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("AUTH_API_KEY_INVALID")
            .WithMessage("x_api_key must be a valid non-empty GUID.");
    }
}
