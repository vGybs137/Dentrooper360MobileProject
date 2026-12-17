using Clinic.Contracts.Sync.Core.Push;
using Clinic.Application.Validation;
using Clinic.Sync.Common.Records;
using Clinic.Sync.Core.FirstSync.Validation;
using Clinic.Sync.Core.Push.Records;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Validation;

public sealed class CorePushRequestPayloadValidator : AbstractValidator<CorePushRequestPayload>
{
    public const int MaxRecordCount = CoreFirstSyncRequestPayloadValidator.MaxRecordCount;

    public CorePushRequestPayloadValidator()
    {
        RuleFor(payload => payload.CustomerId)
            .NotEmpty()
            .WithErrorCode("PUSH_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PUSH_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.BatchId)
            .NotEmpty()
            .WithErrorCode("PUSH_BATCH_ID_REQUIRED")
            .WithMessage("batch_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PUSH_BATCH_ID_INVALID")
            .WithMessage("batch_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.Changes)
            .NotNull()
            .WithErrorCode("PUSH_CHANGES_REQUIRED")
            .WithMessage("changes is required.")
            .NotEmpty()
            .WithErrorCode("PUSH_CHANGES_EMPTY")
            .WithMessage("changes must contain ar least one table.")
            .Must(changes => SyncChangeCounter.Count(changes) <= MaxRecordCount)
            .WithErrorCode("PUSH_CHANGES_TOO_LARGE")
            .WithMessage($"changes must contain at most {MaxRecordCount} records.");
    }
}
