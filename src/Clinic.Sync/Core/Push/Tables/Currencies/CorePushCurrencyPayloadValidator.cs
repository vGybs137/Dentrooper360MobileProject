using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Currencies;

public sealed class CorePushCurrencyPayloadValidator : AbstractValidator<CorePushCurrencyPayload>
{
    public CorePushCurrencyPayloadValidator()
    {
        RuleSet("create_or_update", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_CURRENCY_CORE_ID_REQUIRED")
                .WithMessage("Currency core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Currency core_id has a maximum length of 150 characters.");

            RuleFor(payload => payload.Symbol)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_CURRENCY_SYMBOL_REQUIRED")
                .WithMessage("Currency symbol is required.")
                .MaximumLength(50)
                .WithErrorCode("CORE_PUSH_CURRENCY_SYMBOL_TOO_LONG")
                .WithMessage("Currency symbol has a maximum length of 50 characters.");
        });

        RuleSet("delete", () =>
        {
            RuleFor(payload => payload.CoreId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithErrorCode("CORE_PUSH_CURRENCY_CORE_ID_REQUIRED")
                .WithMessage("Currency core_id is required.")
                .MaximumLength(150)
                .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
                .WithMessage("Currency core_id has a maximum length of 150 characters.");
        });
    }
}
