using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Mobile.Pull.Validation;

public sealed class MobilePullRequestPayloadValidator : AbstractValidator<MobilePullRequestPayload>
{
    public MobilePullRequestPayloadValidator()
    {
        RuleFor(payload => payload.CustomerId)
            .NotEmpty()
            .WithErrorCode("PULL_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PULL_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.LastPulledAt)
            .GreaterThanOrEqualTo(0)
            .WithErrorCode("PULL_LAST_PULLED_AT_INVALID")
            .WithMessage("last_pulled_at must be greater than or equal to 0.")
            .When(payload => payload.LastPulledAt.HasValue);

        RuleFor(payload => payload.SchemaVersion)
            .GreaterThanOrEqualTo(0)
            .WithErrorCode("PULL_SCHEMA_VERSION_INVALID")
            .WithMessage("schema_version must be greater than or equal to 0.")
            .When(payload => payload.SchemaVersion.HasValue);

        RuleFor(payload => payload.Limit)
            .InclusiveBetween(1, Clinic.Sync.Core.Pull.Validation.CorePullRequestPayloadValidator.MaxLimit)
            .WithErrorCode("PULL_LIMIT_INVALID")
            .WithMessage($"limit must be from 1 to {Clinic.Sync.Core.Pull.Validation.CorePullRequestPayloadValidator.MaxLimit}.")
            .When(payload => payload.Limit.HasValue);

        RuleFor(payload => payload.PatientAfterId)
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PULL_PATIENT_AFTER_ID_INVALID")
            .WithMessage("patient_after_id must be a valid non-empty GUID.")
            .When(payload => !string.IsNullOrWhiteSpace(payload.PatientAfterId));
    }
}
