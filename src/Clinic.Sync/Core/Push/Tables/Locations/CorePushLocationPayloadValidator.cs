using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Locations;

public sealed class CorePushLocationPayloadValidator : AbstractValidator<CorePushLocationPayload>
{
    public CorePushLocationPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_LOCATION_CORE_ID_REQUIRED")
                .WithMessage("Location core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Location core_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.NameEn)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_LOCATION_NAME_EN_REQUIRED")
                .WithMessage("Location name_en is required.")
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_LOCATION_NAME_EN_TOO_LONG")
                .WithMessage("Location name_en has a maximum length of 50 characters.");

            RuleFor(payload => payload.NameAr)
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_LOCATION_NAME_AR_TOO_LONG")
                .WithMessage("Location name_ar has a maximum length of 50 characters.");

            RuleFor(payload => payload.NameFr)
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_LOCATION_NAME_FR_TOO_LONG")
                .WithMessage("Location name_fr has a maximum length of 50 characters.");
        });

        RuleSet("delete", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_LOCATION_CORE_ID_REQUIRED")
                .WithMessage("Location core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Location core_id has a maximum length of 150 characters.");
        });
    }
}
