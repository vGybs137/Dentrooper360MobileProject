using Clinic.Contracts.Sync.Core.Push.BloodTypes;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.BloodTypes;

public sealed class CorePushBloodTypePayloadValidator : AbstractValidator<CorePushBloodTypePayload>
{
    public CorePushBloodTypePayloadValidator()
    {
        this.AddIdentityRuleSets("Blood type", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.Name).RequiredText("Blood type", "name", 6);
        });
    }
}
