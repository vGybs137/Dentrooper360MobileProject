using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Payments;

public sealed class CorePushPaymentPayloadValidator : AbstractValidator<CorePushPaymentPayload>
{
    public CorePushPaymentPayloadValidator()
    {
        this.AddIdentityRuleSets("Payment", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.ProviderId).RequiredLookupId("Payment", "provider_id");
            RuleFor(payload => payload.PatientId).RequiredGuid("Payment", "patient_id");
            RuleFor(payload => payload.TypeId).RequiredLookupId("Payment", "type_id");
            RuleFor(payload => payload.MethodId).RequiredLookupId("Payment", "method_id");
            RuleFor(payload => payload.CurrencyId).RequiredLookupId("Payment", "currency_id");
            RuleFor(payload => payload.StatusId).RequiredLookupId("Payment", "status_id");
            RuleFor(payload => payload.Amount).RequiredValue("Payment", "amount");
            RuleFor(payload => payload.Date).RequiredValue("Payment", "date");
        });
    }
}
