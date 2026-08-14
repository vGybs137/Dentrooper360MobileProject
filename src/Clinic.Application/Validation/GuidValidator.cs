namespace Clinic.Application.Validation;

public sealed class GuidValidator
{
    public static bool BeValidNonEmptyGuid(string? value)
    {
        return Guid.TryParse(value, out var guid) && guid != Guid.Empty;
    }
}
