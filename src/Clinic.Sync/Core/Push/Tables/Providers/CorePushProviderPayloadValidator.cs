using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Providers;

public sealed class CorePushProviderPayloadValidator : AbstractValidator<CorePushProviderPayload>
{
    public CorePushProviderPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            AddCoreIdRules();

            RuleFor(payload => payload.PersonId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PROVIDER_PERSON_ID_REQUIRED")
                .WithMessage("Provider person_id is required.")
                .Must(GuidValidator.BeValidNonEmptyGuid)
                .WithErrorCode("CORE_PUSH_PROVIDER_PERSON_ID_INVALID")
                .WithMessage("Provider person_id must be a valid non-empty GUID.");

            RuleFor(payload => payload.Username)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PROVIDER_USERNAME_REQUIRED")
                .WithMessage("Provider username is required.")
                .MaximumLength(15)
                .WithErrorCode("CORE_PUSH_PROVIDER_USERNAME_TOO_LONG")
                .WithMessage("Provider username has a maximum length of 15 characters.");

            RuleFor(payload => payload.Password)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_PROVIDER_PASSWORD_REQUIRED")
                .WithMessage("Provider password is required.");

            RuleFor(payload => payload.WorkingHoursStart)
                .NotNull()
                .WithErrorCode("CORE_PUSH_PROVIDER_WORKING_HOURS_START_REQUIRED")
                .WithMessage("Provider working_hours_start is required.");

            RuleFor(payload => payload.WorkingHoursEnd)
                .NotNull()
                .WithErrorCode("CORE_PUSH_PROVIDER_WORKING_HOURS_END_REQUIRED")
                .WithMessage("Provider working_hours_end is required.");
        });

        RuleSet("delete", AddCoreIdRules);
    }

    private void AddCoreIdRules()
    {
        RuleFor(payload => payload.CoreId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_PROVIDER_CORE_ID_REQUIRED")
            .WithMessage("Provider core_id is required.")
            .MaximumLength(150)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage("Provider core_id has a maximum length of 150 characters.");
    }
}
