using Clinic.Contracts.Sync.Core.Push.Genders;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Genders;

public sealed class CorePushGenderPayloadValidator : AbstractValidator<CorePushGenderPayload>
{
    public CorePushGenderPayloadValidator()
    {
        this.AddIdentityRuleSets("Gender", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Gender", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Gender", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Gender", "name_fr", 50);
        });
    }
}
