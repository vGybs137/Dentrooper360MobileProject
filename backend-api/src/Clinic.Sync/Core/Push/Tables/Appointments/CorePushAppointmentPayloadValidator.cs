using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Appointments;

public sealed class CorePushAppointmentPayloadValidator : AbstractValidator<CorePushAppointmentPayload>
{
    public CorePushAppointmentPayloadValidator()
    {
        this.AddIdentityRuleSets(
            "Appointment",
            payload => payload.CoreId,
            () =>
            {
                RuleFor(payload => payload.ProviderId).RequiredLookupId("Appointment", "provider_id");
                RuleFor(payload => payload.PatientId).OptionalGuid("Appointment", "patient_id");
                RuleFor(payload => payload.TypeId).OptionalLookupId("Appointment", "type_id");
                RuleFor(payload => payload.LocationId).OptionalLookupId("Appointment", "location_id");
                RuleFor(payload => payload.Subject).RequiredText("Appointment", "subject", 250);
                RuleFor(payload => payload.Status).OptionalText("Appointment", "status", 50);
                RuleFor(payload => payload.Description).OptionalText("Appointment", "description", 150);
                RuleFor(payload => payload.StartTime).RequiredValue("Appointment", "start_time");
                RuleFor(payload => payload.EndTime).RequiredValue("Appointment", "end_time");
            },
            payload => payload.MobileId);
    }
}
