using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Patients;

public sealed class CorePushPatientPayloadValidator : AbstractValidator<CorePushPatientPayload>
{
    public CorePushPatientPayloadValidator()
    {
        this.AddIdentityRuleSets(
            "Patient",
            payload => payload.CoreId,
            () =>
            {
                RuleFor(payload => payload.PersonId).RequiredGuid("Patient", "person_id");
                RuleFor(payload => payload.CurrencyId).OptionalLookupId("Patient", "currency_id");
                RuleFor(payload => payload.ReferralSource).OptionalText("Patient", "referral_source", 150);
            },
            payload => payload.MobileId);
    }
}
