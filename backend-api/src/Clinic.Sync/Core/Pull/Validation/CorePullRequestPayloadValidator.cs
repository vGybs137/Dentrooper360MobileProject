using Clinic.Contracts.Sync.Core.Pull;
using Clinic.Application.Validation;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Pull.Records;
using FluentValidation;

namespace Clinic.Sync.Core.Pull.Validation;

public sealed class CorePullRequestPayloadValidator : AbstractValidator<CorePullRequestPayload>
{
    public const int DefaultLimit = 250;
    public const int MaxLimit = 1000;

    public CorePullRequestPayloadValidator()
    {
        RuleFor(payload => payload.CustomerId)
            .NotEmpty()
            .WithErrorCode("PULL_CUSTOMER_ID_REQUIRED")
            .WithMessage("customer_id is required.")
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode("PULL_CUSTOMER_ID_INVALID")
            .WithMessage("customer_id must be a valid non-empty GUID.");

        RuleForEach(payload => payload.Tables)
            .Must(table => CorePullTableMap.TryGetEntityType(table, out _))
            .WithErrorCode("PULL_TABLE_INVALID")
            .WithMessage("tables may only contain persons, patients, or appointments.");

        RuleFor(payload => payload.Limit)
            .GreaterThan(0)
            .WithErrorCode("PULL_LIMIT_INVALID")
            .WithMessage("limit must be greater than 0.")
            .LessThanOrEqualTo(MaxLimit)
            .WithErrorCode("PULL_LIMIT_INVALID")
            .WithMessage($"limit must be less than or equal to {MaxLimit}.")
            .When(payload => payload.Limit.HasValue);
    }
}
