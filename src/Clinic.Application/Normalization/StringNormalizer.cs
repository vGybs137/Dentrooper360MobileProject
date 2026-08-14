namespace Clinic.Application.Normalization;

public static class StringNormalizer
{
    public static string Normalize(string value, bool toLower = false, bool toUpper = false)
    {
        string normalized = value.Trim();

        return ApplyOptions(normalized, toLower, toUpper);
    }

    public static string? NormalizeOptional(string? value, bool toLower = false, bool toUpper = false)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        string normalized = value.Trim();

        return ApplyOptions(normalized, toLower, toUpper);
    }

    public static string Capitalize(string text)
    {
        if (string.IsNullOrEmpty(text))
            return Normalize(text);

        return Normalize(char.ToUpperInvariant(text[0]) + text[1..].ToLowerInvariant());
    }

    public static string? CapitalizeOptional(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return NormalizeOptional(text);

        return NormalizeOptional(char.ToUpperInvariant(text[0]) + text[1..].ToLowerInvariant());
    }

    private static string ApplyOptions(string text, bool toLower, bool toUpper)
    {
        if (toLower && toUpper)
        {
            throw new ArgumentException("Text cannot be both lower case and upper case.");
        }

        if (toLower)
        {
            return text.ToLowerInvariant();
        }

        if (toUpper)
        {
            return text.ToUpperInvariant();
        }

        return text;
    }
}
