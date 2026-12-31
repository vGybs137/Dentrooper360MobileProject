using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Application.Validation;
using Clinic.Sync.Common.Tables;
using FluentValidation;

namespace Clinic.Sync.Core.Ack.Validation;

public sealed class CoreAckRequestPayloadValidator : AbstractValidator<CoreAckRequestPayload>
{
    public CoreAckRequestPayloadValidator()
    {
        RuleFor(payload => payload.CustomerId)
            .NotEmpty()
            .WithErrorCode("ACK_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("ACK_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleFor(payload => payload.BatchId)
            .NotEmpty()
            .WithErrorCode("ACK_BATCH_ID_REQUIRED")
            .WithMessage("batch_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("ACK_BATCH_ID_INVALID")
            .WithMessage("batch_id must be a valid non-empty GUID.");

        RuleForEach(payload => payload.Created)
            .ChildRules(created =>
            {
                created.RuleFor(item => item.OperationId)
                    .NotEmpty()
                    .WithErrorCode("ACK_OPERATION_ID_REQUIRED")
                    .WithMessage("created.operation_id is required.")
                    .Must(GuidValidator.BeValidNonEmptyGuid)
                    .WithErrorCode("ACK_OPERATION_ID_INVALID")
                    .WithMessage("created.operation_id must be a valid non-empty GUID.");

                created.RuleFor(item => item.Table)
                    .NotEmpty()
                    .WithErrorCode("ACK_CREATED_TABLE_REQUIRED")
                    .WithMessage("created.table is required.")
                    .Must(table => CorePullTableMap.TryGetEntityType(table, out _))
                    .WithErrorCode("ACK_CREATED_TABLE_INVALID")
                    .WithMessage("created.table must be persons, patients, or appointments.");

                created.RuleFor(item => item.MobileId)
                    .NotEmpty()
                    .WithErrorCode("ACK_CREATED_MOBILE_ID_REQUIRED")
                    .WithMessage("created.mobile_id is required.")
                    .Must(GuidValidator.BeValidNonEmptyGuid)
                    .WithErrorCode("ACK_CREATED_MOBILE_ID_INVALID")
                    .WithMessage("created.mobile_id must be a valid non-empty GUID.");

                created.RuleFor(item => item.CoreId)
                    .NotEmpty()
                    .WithErrorCode("ACK_CREATED_CORE_ID_REQUIRED")
                    .WithMessage("created.core_id is required.");
            });

        RuleForEach(payload => payload.Errors)
            .ChildRules(issue => AddIssueRules(issue, "errors"));

        RuleForEach(payload => payload.Conflicts)
            .ChildRules(issue => AddIssueRules(issue, "conflicts"));
    }

    private static void AddIssueRules(InlineValidator<CoreAckIssue> issue, string collectionName)
    {
        issue.RuleFor(item => item.OperationId)
            .NotEmpty()
            .WithErrorCode("ACK_OPERATION_ID_REQUIRED")
            .WithMessage($"{collectionName}.operation_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("ACK_OPERATION_ID_INVALID")
            .WithMessage($"{collectionName}.operation_id must be a valid non-empty GUID.");

        issue.RuleFor(item => item.Table)
            .NotEmpty()
            .WithErrorCode("ACK_ISSUE_TABLE_REQUIRED")
            .WithMessage($"{collectionName}.table is required.")
            .Must(table => CorePullTableMap.TryGetEntityType(table, out _))
            .WithErrorCode("ACK_ISSUE_TABLE_INVALID")
            .WithMessage($"{collectionName}.table must be persons, patients, or appointments.");

        issue.RuleFor(item => item.MobileId)
            .NotEmpty()
            .WithErrorCode("ACK_ISSUE_MOBILE_ID_REQUIRED")
            .WithMessage($"{collectionName}.mobile_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("ACK_ISSUE_MOBILE_ID_INVALID")
            .WithMessage($"{collectionName}.mobile_id must be a valid non-empty GUID.");
    }
}
