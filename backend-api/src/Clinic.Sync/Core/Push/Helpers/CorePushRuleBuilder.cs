using Clinic.Contracts.Sync.Core.Push;
using System.Linq.Expressions;
using Clinic.Application.Validation;
using Clinic.Sync.Common;
using Clinic.Sync.Core.Push.Abstraction;
using FluentValidation;

namespace Clinic.Sync.Core.Push.Helpers;

public static class CorePushRuleBuilder
{
    public const int CoreIdMaxLength = 150;

    public static void AddIdentityRuleSets<T>(
        this AbstractValidator<T> validator,
        string entityLabel,
        Expression<Func<T, string?>> coreId,
        Action configureCreateOrUpdate,
        Expression<Func<T, string?>>? mobileId = null)
        where T : ICorePushSyncTablePayload
    {
        void AddIdentity()
        {
            if (mobileId is not null)
                validator.RuleFor(mobileId).RequiredMobileId(entityLabel);

            validator.RuleFor(coreId).RequiredCoreId(entityLabel);
        }

        validator.RuleSet("create_or_update", () =>
        {
            AddIdentity();
            validator.RuleFor(payload => payload.CreatedAt).RequiredValue(entityLabel, "created_at");
            configureCreateOrUpdate();
        });

        validator.RuleSet("delete", () =>
        {
            AddIdentity();
            validator.RuleFor(payload => payload.DeletedAt).RequiredValue(entityLabel, "deleted_at");
        });
    }

    public static IRuleBuilderOptions<T, string?> RequiredCoreId<T>(
        this IRuleBuilderInitial<T, string?> ruleBuilder,
        string entityLabel)
    {
        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(RequiredCode(entityLabel, "core_id"))
            .WithMessage(RequiredMessage(entityLabel, "core_id"))
            .MaximumLength(CoreIdMaxLength)
            .WithErrorCode("CORE_PUSH_CORE_ID_TOO_LONG")
            .WithMessage($"{entityLabel} core_id has a maximum length of {CoreIdMaxLength} characters.");
    }

    public static IRuleBuilderOptions<T, string?> RequiredMobileId<T>(
        this IRuleBuilderInitial<T, string?> ruleBuilder,
        string entityLabel)
    {
        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(RequiredCode(entityLabel, "mobile_id"))
            .WithMessage(RequiredMessage(entityLabel, "mobile_id"))
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode(InvalidCode(entityLabel, "mobile_id"))
            .WithMessage($"{entityLabel} mobile_id must be a valid non-empty GUID.");
    }

    public static IRuleBuilderOptions<T, string?> RequiredGuid<T>(
        this IRuleBuilderInitial<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName)
    {
        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(RequiredCode(entityLabel, fieldName))
            .WithMessage(RequiredMessage(entityLabel, fieldName))
            .Must(GuidValidator.BeValidNonEmptyGuid)
            .WithErrorCode(InvalidCode(entityLabel, fieldName))
            .WithMessage($"{entityLabel} {fieldName} must be a valid non-empty GUID.");
    }

    public static IRuleBuilderOptions<T, string?> OptionalGuid<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName)
    {
        return ruleBuilder
            .Must(value => string.IsNullOrWhiteSpace(value) || GuidValidator.BeValidNonEmptyGuid(value))
            .WithErrorCode(InvalidCode(entityLabel, fieldName))
            .WithMessage($"{entityLabel} {fieldName} must be a valid non-empty GUID.");
    }

    public static IRuleBuilderOptions<T, string?> RequiredLookupId<T>(
        this IRuleBuilderInitial<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName)
    {
        return ruleBuilder.RequiredText(entityLabel, fieldName, CoreIdMaxLength);
    }

    public static IRuleBuilderOptions<T, string?> OptionalLookupId<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName)
    {
        return ruleBuilder.OptionalText(entityLabel, fieldName, CoreIdMaxLength);
    }

    public static IRuleBuilderOptions<T, string?> RequiredText<T>(
        this IRuleBuilderInitial<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName,
        int maxLength)
    {
        return ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(RequiredCode(entityLabel, fieldName))
            .WithMessage(RequiredMessage(entityLabel, fieldName))
            .MaximumLength(maxLength)
            .WithErrorCode(TooLongCode(entityLabel, fieldName))
            .WithMessage(TooLongMessage(entityLabel, fieldName, maxLength));
    }

    public static IRuleBuilderOptions<T, string?> OptionalText<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName,
        int maxLength)
    {
        return ruleBuilder
            .MaximumLength(maxLength)
            .WithErrorCode(TooLongCode(entityLabel, fieldName))
            .WithMessage(TooLongMessage(entityLabel, fieldName, maxLength));
    }

    public static IRuleBuilderOptions<T, string?> Required<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName)
    {
        return ruleBuilder
            .NotEmpty()
            .WithErrorCode(RequiredCode(entityLabel, fieldName))
            .WithMessage(RequiredMessage(entityLabel, fieldName));
    }

    public static IRuleBuilderOptions<T, TProperty?> RequiredValue<T, TProperty>(
        this IRuleBuilder<T, TProperty?> ruleBuilder,
        string entityLabel,
        string fieldName)
        where TProperty : struct
    {
        return ruleBuilder
            .NotNull()
            .WithErrorCode(RequiredCode(entityLabel, fieldName))
            .WithMessage(RequiredMessage(entityLabel, fieldName));
    }

    public static IRuleBuilderOptions<T, string?> OptionalBase64<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string entityLabel,
        string fieldName)
    {
        return ruleBuilder
            .Must(value => string.IsNullOrWhiteSpace(value) || BeValidBase64(value))
            .WithErrorCode(InvalidCode(entityLabel, fieldName))
            .WithMessage($"{entityLabel} {fieldName} must be a valid base64 string.");
    }

    private static bool BeValidBase64(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        if (ProfilePhotoLimit.ExceedsEncodedLimit(value))
            return false;

        try
        {
            Convert.FromBase64String(value.Trim());
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string RequiredCode(string entityLabel, string fieldName)
        => $"CORE_PUSH_{ToCode(entityLabel)}_{ToCode(fieldName)}_REQUIRED";

    private static string TooLongCode(string entityLabel, string fieldName)
        => $"CORE_PUSH_{ToCode(entityLabel)}_{ToCode(fieldName)}_TOO_LONG";

    private static string InvalidCode(string entityLabel, string fieldName)
        => $"CORE_PUSH_{ToCode(entityLabel)}_{ToCode(fieldName)}_INVALID";

    private static string RequiredMessage(string entityLabel, string fieldName)
        => $"{entityLabel} {fieldName} is required.";

    private static string TooLongMessage(string entityLabel, string fieldName, int maxLength)
        => $"{entityLabel} {fieldName} has a maximum length of {maxLength} characters.";

    private static string ToCode(string value)
        => value.Trim().Replace(' ', '_').ToUpperInvariant();
}
