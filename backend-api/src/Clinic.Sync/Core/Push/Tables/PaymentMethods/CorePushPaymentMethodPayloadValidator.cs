using Clinic.Contracts.Sync.Core.Push.PaymentMethods;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.PaymentMethods;

public sealed class CorePushPaymentMethodPayloadValidator : AbstractValidator<CorePushPaymentMethodPayload>
{
    public CorePushPaymentMethodPayloadValidator()
    {
        this.AddIdentityRuleSets("Payment method", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Payment method", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Payment method", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Payment method", "name_fr", 50);
        });
    }
}
