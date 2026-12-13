using Clinic.Contracts.Sync.Core.Push.Recalls;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Recalls;

public sealed class CorePushRecallPayloadValidator : AbstractValidator<CorePushRecallPayload>
{
    public CorePushRecallPayloadValidator()
    {
        this.AddIdentityRuleSets("Recall", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.ProviderId).RequiredLookupId("Recall", "provider_id");
            RuleFor(payload => payload.PatientId).RequiredGuid("Recall", "patient_id");
            RuleFor(payload => payload.AppointmentId).OptionalGuid("Recall", "appointment_id");
            RuleFor(payload => payload.ServiceCode).OptionalText("Recall", "service_code", 50);
            RuleFor(payload => payload.ServiceNameEn).RequiredText("Recall", "service_name_en", 255);
            RuleFor(payload => payload.ServiceNameAr).OptionalText("Recall", "service_name_ar", 255);
            RuleFor(payload => payload.ServiceNameFr).OptionalText("Recall", "service_name_fr", 255);
            RuleFor(payload => payload.Interval).RequiredValue("Recall", "interval");
            RuleFor(payload => payload.ReminderInterval).RequiredValue("Recall", "reminder_interval");
            RuleFor(payload => payload.Date).RequiredValue("Recall", "date");
            RuleFor(payload => payload.DueDate).RequiredValue("Recall", "due_date");
        });
    }
}
