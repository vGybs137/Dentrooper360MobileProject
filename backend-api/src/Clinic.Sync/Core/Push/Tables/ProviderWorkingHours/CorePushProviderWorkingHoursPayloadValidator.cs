using Clinic.Contracts.Sync.Core.Push.ProviderWorkingHours;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.ProviderWorkingHours;

public sealed class CorePushProviderWorkingHoursPayloadValidator
    : AbstractValidator<CorePushProviderWorkingHoursPayload>
{
    public CorePushProviderWorkingHoursPayloadValidator()
    {
        this.AddIdentityRuleSets("Provider working hours", payload => payload.CoreId, () =>
        {
            RuleFor(payload => payload.ProviderId)
                .RequiredLookupId("Provider working hours", "provider_id");
            RuleFor(payload => payload.DayOfWeek)
                .RequiredValue("Provider working hours", "day_of_week")
                .Must(day => day is >= 0 and <= 6)
                .WithErrorCode("CORE_PUSH_PROVIDER_WORKING_HOURS_DAY_OF_WEEK_INVALID")
                .WithMessage("Provider working hours day_of_week must be between 0 (Sunday) and 6 (Saturday).");
            RuleFor(payload => payload.StartHour)
                .RequiredValue("Provider working hours", "start_hour");
            RuleFor(payload => payload.EndHour)
                .RequiredValue("Provider working hours", "end_hour");
        });
    }
}
