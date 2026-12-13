using Clinic.Contracts.Sync.Core.FirstSync;
using System.Text.Json;
using Clinic.Application.Validation;
using FluentValidation;

namespace Clinic.Sync.Core.FirstSync.Validation;

public sealed class CoreFirstSyncRequestPayloadValidator : AbstractValidator<CoreFirstSyncRequestPayload>
{
    /// <summary>
    /// Matches the measured first-sync flush. A larger body cannot be persisted in one Contains lookup.
    /// </summary>
    public const int MaxRecordCount = 2000;

    public CoreFirstSyncRequestPayloadValidator()
    {
        RuleFor(payload => payload.CustomerId)
            .NotEmpty()
            .WithErrorCode("FIRST_SYNC_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("FIRST_SYNC_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.BatchId)
            .NotEmpty()
            .WithErrorCode("FIRST_SYNC_BATCH_ID_REQUIRED")
            .WithMessage("batch_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("FIRST_SYNC_BATCH_ID_INVALID")
            .WithMessage("batch_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.Changes)
            .NotNull()
            .WithErrorCode("FIRST_SYNC_CHANGES_REQUIRED")
            .WithMessage("changes is required.")
            .Must(HasAtLeastOneRecord)
            .WithErrorCode("FIRST_SYNC_CHANGES_EMPTY")
            .WithMessage("changes must contain at least one table with records.")
            .Must(changes => CountRecords(changes) <= MaxRecordCount)
            .WithErrorCode("FIRST_SYNC_CHANGES_TOO_LARGE")
            .WithMessage($"changes must contain at most {MaxRecordCount} records.");

        RuleForEach(payload => payload.Changes!)
            .OverrideIndexer((payload, collection, element, index) => element.Key)
            .ChildRules(table =>
            {
                table.RuleFor(pair => pair.Value)
                    .NotNull()
                    .WithErrorCode("FIRST_SYNC_TABLE_RECORDS_REQUIRED")
                    .WithMessage(pair => $"changes['{pair.Key}'] must be a record array.");
            })
            .When(payload => payload.Changes is not null);
    }

    private static bool HasAtLeastOneRecord(Dictionary<string, List<JsonElement>>? changes)
    {
        if (changes is null || changes.Count == 0)
            return false;

        return changes.Values.Any(records => records is { Count: > 0 });
    }

    private static int CountRecords(Dictionary<string, List<JsonElement>>? changes)
    {
        if (changes is null)
            return 0;

        var count = 0;
        foreach (List<JsonElement> records in changes.Values)
            count += records?.Count ?? 0;

        return count;
    }
}
