using Clinic.Contracts.Sync.Core.Push.AppointmentTypes;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.AppointmentTypes;

public sealed class CorePushAppointmentTypePayloadValidator : AbstractValidator<CorePushAppointmentTypePayload>
{
    public CorePushAppointmentTypePayloadValidator()
    {
        this.AddIdentityRuleSets("Appointment type", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Appointment type", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Appointment type", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Appointment type", "name_fr", 50);
        });
    }
}
