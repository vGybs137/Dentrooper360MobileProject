using Clinic.Contracts.Sync.Core.Push.Locations;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Locations;

public sealed class CorePushLocationPayloadValidator : AbstractValidator<CorePushLocationPayload>
{
    public CorePushLocationPayloadValidator()
    {
        this.AddIdentityRuleSets("Location", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Location", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Location", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Location", "name_fr", 50);
        });
    }
}
