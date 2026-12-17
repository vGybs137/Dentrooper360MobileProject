using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using FluentValidation;

namespace Clinic.Application.Security.Authentication;

public sealed class VerifyCustomerRequestValidator : AbstractValidator<VerifyCustomerRequest>
{
    public VerifyCustomerRequestValidator()
    {
        RuleFor(request => request.CustomerId)
            .NotEmpty()
            .WithErrorCode("AUTH_CUSTOMER_ID_REQUIRED")
            .WithMessage("customerId is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("AUTH_CUSTOMER_ID_INVALID")
            .WithMessage("customerId must be a valid non-empty GUID.");

        RuleFor(request => request.ProductId)
            .NotEmpty()
            .WithErrorCode("AUTH_PRODUCT_ID_REQUIRED")
            .WithMessage("productId is required.")
            .MaximumLength(100)
            .WithErrorCode("AUTH_PRODUCT_ID_INVALID")
            .WithMessage("productId must be at most 100 characters.");
    }
}
