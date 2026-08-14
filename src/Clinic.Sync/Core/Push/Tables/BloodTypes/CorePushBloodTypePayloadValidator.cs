using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.BloodTypes;

public sealed class CorePushBloodTypePayloadValidator : AbstractValidator<CorePushBloodTypePayload>
{
    public CorePushBloodTypePayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_BLOOD_TYPE_CORE_ID_REQUIRED")
                .WithMessage("Blood type core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Blood type core_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_BLOOD_TYPE_NAME_REQUIRED")
                .WithMessage("Blood type name is required.")
                .MaximumLength(6)
                .WithErrorCode("CORE_PUSH_BLOOD_TYPE_NAME_TOO_LONG")
                .WithMessage("Blood type name has a maximum length of 6 characters.");
        });

        RuleSet("delete", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_BLOOD_TYPE_CORE_ID_REQUIRED")
                .WithMessage("Blood type core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Blood type core_id has a maximum length of 150 characters.");
        });
    }
}
