using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Appointments;

public sealed class CorePushAppointmentPayloadValidator : AbstractValidator<CorePushAppointmentPayload>
{
    public CorePushAppointmentPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            AddIdentityRules();

            RuleFor(payload => payload.ProviderId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_APPOINTMENT_PROVIDER_ID_REQUIRED")
                .WithMessage("Appointment provider_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_APPOINTMENT_PROVIDER_ID_TOO_LONG")
                .WithMessage("Appointment provider_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.PatientId)
                .Must(GuidValidator.BeValidNonEmptyGuid)
                .When(payload => !string.IsNullOrWhiteSpace(payload.PatientId))
                .WithErrorCode("CORE_PUSH_APPOINTMENT_PATIENT_ID_INVALID")
                .WithMessage("Appointment patient_id must be a valid non-empty GUID.");

            RuleFor(payload => payload.TypeId)
                .MaximumLength(150)
                .When(payload => !string.IsNullOrWhiteSpace(payload.TypeId))
                .WithErrorCode("CORE_PUSH_APPOINTMENT_TYPE_ID_TOO_LONG")
                .WithMessage("Appointment type_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.LocationId)
                .MaximumLength(150)
                .When(payload => !string.IsNullOrWhiteSpace(payload.LocationId))
                .WithErrorCode("CORE_PUSH_APPOINTMENT_LOCATION_ID_TOO_LONG")
                .WithMessage("Appointment location_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.Subject)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_APPOINTMENT_SUBJECT_REQUIRED")
                .WithMessage("Appointment subject is required.")
                .MaximumLength(250)
                .WithErrorCode("CORE_PUSH_APPOINTMENT_SUBJECT_TOO_LONG")
                .WithMessage("Appointment subject has a maximum length of 250 characters.");

            RuleFor(payload => payload.Status)
                .MaximumLength(50)
                .When(payload => !string.IsNullOrWhiteSpace(payload.Status))
                .WithErrorCode("CORE_PUSH_APPOINTMENT_STATUS_TOO_LONG")
                .WithMessage("Appointment status has a maximum length of 50 characters.");

            RuleFor(payload => payload.Description)
                .MaximumLength(150)
                .When(payload => !string.IsNullOrWhiteSpace(payload.Description))
                .WithErrorCode("CORE_PUSH_APPOINTMENT_DESCRIPTION_TOO_LONG")
                .WithMessage("Appointment description has a maximum length of 150 characters.");

            RuleFor(payload => payload.StartTime)
                .NotNull()
                .WithErrorCode("CORE_PUSH_APPOINTMENT_START_TIME_REQUIRED")
                .WithMessage("Appointment start_time is required.");

            RuleFor(payload => payload.EndTime)
                .NotNull()
                .WithErrorCode("CORE_PUSH_APPOINTMENT_END_TIME_REQUIRED")
                .WithMessage("Appointment end_time is required.");
        });

        RuleSet("delete", AddIdentityRules);
    }

    private void AddIdentityRules()
    {
        RuleFor(payload => payload.MobileId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_APPOINTMENT_MOBILE_ID_REQUIRED")
            .WithMessage("Appointment mobile_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("CORE_PUSH_APPOINTMENT_MOBILE_ID_INVALID")
            .WithMessage("Appointment mobile_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.CoreId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("CORE_PUSH_APPOINTMENT_CORE_ID_REQUIRED")
            .WithMessage("Appointment core_id is required.")
            .MaximumLength(150)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage("Appointment core_id has a maximum length of 150 characters.");
    }
}
