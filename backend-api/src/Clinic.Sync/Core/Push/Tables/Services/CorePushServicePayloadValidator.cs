using Clinic.Contracts.Sync.Core.Push.Services;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Services;

public sealed class CorePushServicePayloadValidator : AbstractValidator<CorePushServicePayload>
{
    public CorePushServicePayloadValidator()
    {
        this.AddIdentityRuleSets("Service", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.ProviderId).RequiredLookupId("Service", "provider_id");
            RuleFor(payload => payload.PatientId).RequiredGuid("Service", "patient_id");
            RuleFor(payload => payload.StatusId).RequiredLookupId("Service", "status_id");
            RuleFor(payload => payload.Code).OptionalText("Service", "code", 50);
            RuleFor(payload => payload.NameEn).RequiredText("Service", "name_en", 255);
            RuleFor(payload => payload.NameAr).OptionalText("Service", "name_ar", 255);
            RuleFor(payload => payload.NameFr).OptionalText("Service", "name_fr", 255);
            RuleFor(payload => payload.Date).RequiredValue("Service", "date");
            RuleFor(payload => payload.Fee).RequiredValue("Service", "fee");
        });
    }
}
