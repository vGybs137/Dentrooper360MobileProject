using Clinic.Contracts.Sync.Core.Push.ServiceStatuses;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.ServiceStatuses;

public sealed class CorePushServiceStatusPayloadValidator : AbstractValidator<CorePushServiceStatusPayload>
{
    public CorePushServiceStatusPayloadValidator()
    {
        this.AddIdentityRuleSets("Service status", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Service status", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Service status", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Service status", "name_fr", 50);
        });
    }
}
