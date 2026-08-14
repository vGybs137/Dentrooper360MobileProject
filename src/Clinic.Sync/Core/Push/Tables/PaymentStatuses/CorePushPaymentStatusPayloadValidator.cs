using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.PaymentStatuses;

public sealed class CorePushPaymentStatusPayloadValidator : AbstractValidator<CorePushPaymentStatusPayload>
{
    public CorePushPaymentStatusPayloadValidator()
    {
        this.AddIdentityRuleSets("Payment status", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.NameEn).RequiredText("Payment status", "name_en", 50);
            RuleFor(payload => payload.NameAr).OptionalText("Payment status", "name_ar", 50);
            RuleFor(payload => payload.NameFr).OptionalText("Payment status", "name_fr", 50);
        });
    }
}
