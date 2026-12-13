using Clinic.Contracts.Sync.Core.Push.Titles;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Titles;

public sealed class CorePushTitlePayloadValidator : AbstractValidator<CorePushTitlePayload>
{
    public CorePushTitlePayloadValidator()
    {
        this.AddIdentityRuleSets("Title", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Title", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Title", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Title", "name_fr", 50);
        });
    }
}
