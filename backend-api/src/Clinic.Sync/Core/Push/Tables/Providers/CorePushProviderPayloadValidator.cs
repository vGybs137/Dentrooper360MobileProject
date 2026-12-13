using Clinic.Contracts.Sync.Core.Push.Providers;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Providers;

public sealed class CorePushProviderPayloadValidator : AbstractValidator<CorePushProviderPayload>
{
    public CorePushProviderPayloadValidator()
    {
        this.AddIdentityRuleSets("Provider", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.PersonId).RequiredGuid("Provider", "person_id");
            RuleFor(payload => payload.Username).RequiredText("Provider", "username", 15);
            RuleFor(payload => payload.Password).Required("Provider", "password");
            RuleFor(payload => payload.RoleId).RequiredText("Provider", "role_id", 64);
        });
    }
}
