using Clinic.Contracts.Sync.Core.Push.Currencies;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Currencies;

public sealed class CorePushCurrencyPayloadValidator : AbstractValidator<CorePushCurrencyPayload>
{
    public CorePushCurrencyPayloadValidator()
    {
        this.AddIdentityRuleSets("Currency", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.Symbol).RequiredText("Currency", "symbol", 50);
        });
    }
}
