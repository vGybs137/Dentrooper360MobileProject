using Clinic.Contracts.Sync.Core.Push.Persons;
using Clinic.Sync.Core.Push.Helpers;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Tables.Persons;

public sealed class CorePushPersonPayloadValidator : AbstractValidator<CorePushPersonPayload>
{
    public CorePushPersonPayloadValidator()
    {
        this.AddIdentityRuleSets(
            "Person",
            payload => payload.CoreId,
            () =>
            {
                RuleFor(payload => payload.GenderId).OptionalLookupId("Person", "gender_id");
                RuleFor(payload => payload.BloodTypeId).OptionalLookupId("Person", "blood_type_id");
                RuleFor(payload => payload.TitleId).OptionalLookupId("Person", "title_id");
                RuleFor(payload => payload.FirstName).OptionalText("Person", "first_name", 75);
                RuleFor(payload => payload.FatherName).OptionalText("Person", "father_name", 75);
                RuleFor(payload => payload.LastName).OptionalText("Person", "last_name", 75);
                RuleFor(payload => payload.Address).OptionalText("Person", "address", 450);
                RuleFor(payload => payload.CountryCode).OptionalText("Person", "country_code", 5);
                RuleFor(payload => payload.PhoneNumber).OptionalText("Person", "phone_number", 50);
                RuleFor(payload => payload.EmailAddress).OptionalText("Person", "email_address", 150);
                RuleFor(payload => payload.ProfilePhoto).OptionalBase64("Person", "profile_photo");
            },
            payload => payload.MobileId);
    }
}
