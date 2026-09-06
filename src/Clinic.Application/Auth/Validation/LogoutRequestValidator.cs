using Clinic.Contracts.Auth;
using FluentValidation;

namespace Clinic.Application.Auth.Validation;

public sealed class LogoutRequestValidator : AbstractValidator<LogoutRequest>
{
    public LogoutRequestValidator()
    {
        RuleFor(request => request.RefreshToken)
            .NotEmpty()
            .WithErrorCode("AUTH_REFRESH_TOKEN_REQUIRED")
            .WithMessage("refresh_token is required.");
    }
}
