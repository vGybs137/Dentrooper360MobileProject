using Clinic.Contracts.Sync.Core.Push.PaymentTypes;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.PaymentTypes;

public sealed class CorePushPaymentTypePayloadValidator : AbstractValidator<CorePushPaymentTypePayload>
{
    public CorePushPaymentTypePayloadValidator()
    {
        this.AddIdentityRuleSets("Payment type", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Payment type", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Payment type", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Payment type", "name_fr", 50);
        });
    }
}
