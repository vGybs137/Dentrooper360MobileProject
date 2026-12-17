using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Application.Validation;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.FirstSync.Validation;
using Clinic.Sync.Mobile.Push.Records;
using FluentValidation;

namespace Clinic.Sync.Mobile.Push.Validation;

public sealed class MobilePushRequestPayloadValidator : AbstractValidator<MobilePushRequestPayload>
{
    public const int MaxRecordCount = CoreFirstSyncRequestPayloadValidator.MaxRecordCount;

    public MobilePushRequestPayloadValidator()
    {
        RuleFor(payload => payload.CustomerId)
            .NotEmpty()
            .WithErrorCode("PUSH_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PUSH_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.LastPulledAt)
            .GreaterThanOrEqualTo(0)
            .WithErrorCode("PUSH_LAST_PULLED_AT_INVALID")
            .WithMessage("last_pulled_at must be greater than or equal to 0.")
            .When(payload => payload.LastPulledAt.HasValue);

        RuleFor(payload => payload.Changes)
            .NotNull()
            .WithErrorCode("PUSH_CHANGES_REQUIRED")
            .WithMessage("changes is required.");

        RuleForEach(payload => payload.Changes!.Keys)
            .Must(MobileSyncTableNames.IsSupported)
            .WithErrorCode("PUSH_TABLE_INVALID")
            .WithMessage("changes may only contain appointment_types, locations, patients, appointments, services, payments, or recalls.")
            .When(payload => payload.Changes is not null);

        RuleFor(payload => payload.Changes)
            .Must(changes => SyncChangeCounter.Count(changes) <= MaxRecordCount)
            .WithErrorCode("PUSH_CHANGES_TOO_LARGE")
            .WithMessage($"changes must contain at most {MaxRecordCount} records.")
            .When(payload => payload.Changes is not null);
    }
}
