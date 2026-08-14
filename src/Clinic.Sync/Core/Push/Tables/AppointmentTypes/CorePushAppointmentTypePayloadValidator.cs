using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.AppointmentTypes;

public sealed class CorePushAppointmentTypePayloadValidator : AbstractValidator<CorePushAppointmentTypePayload>
{
    public CorePushAppointmentTypePayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_APPOINTMENT_TYPE_CORE_ID_REQUIRED")
                .WithMessage("Appointment type core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Appointment type core_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.NameEn)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_APPOINTMENT_TYPE_NAME_EN_REQUIRED")
                .WithMessage("Appointment type name_en is required.")
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_APPOINTMENT_TYPE_NAME_EN_TOO_LONG")
                .WithMessage("Appointment type name_en has a maximum length of 50 characters.");

            RuleFor(payload => payload.NameAr)
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_APPOINTMENT_TYPE_NAME_AR_TOO_LONG")
                .WithMessage("Appointment type name_ar has a maximum length of 50 characters.");

            RuleFor(payload => payload.NameFr)
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_APPOINTMENT_TYPE_NAME_FR_TOO_LONG")
                .WithMessage("Appointment type name_fr has a maximum length of 50 characters.");
        });

        RuleSet("delete", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_APPOINTMENT_TYPE_CORE_ID_REQUIRED")
                .WithMessage("Appointment type core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Appointment type core_id has a maximum length of 150 characters.");
        });
    }
}
