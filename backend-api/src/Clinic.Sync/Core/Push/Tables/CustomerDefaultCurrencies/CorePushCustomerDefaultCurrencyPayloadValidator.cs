using Clinic.Contracts.Sync.Core.Push.CustomerDefaultCurrencies;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.CustomerDefaultCurrencies;

public sealed class CorePushCustomerDefaultCurrencyPayloadValidator
    : AbstractValidator<CorePushCustomerDefaultCurrencyPayload>
{
    public CorePushCustomerDefaultCurrencyPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            RuleFor(payload => payload.CreatedAt)
                .RequiredValue("Customer default currency", "created_at");
            RuleFor(payload => payload.CurrencyId)
                .RequiredLookupId("Customer default currency", "currency_id");
        });

        RuleSet("delete", () =>
        {
            RuleFor(payload => payload.DeletedAt)
                .RequiredValue("Customer default currency", "deleted_at");
        });
    }
}
