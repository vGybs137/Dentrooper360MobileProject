namespace Clinic.Application.Security.Authentication;

public static class PersonFullNameComposer
{
    public static string Compose(string? firstName, string? fatherName, string? lastName)
    {
        List<string> parts = [];

        if (!string.IsNullOrWhiteSpace(firstName))
            parts.Add(firstName.Trim());

        if (!string.IsNullOrWhiteSpace(fatherName))
            parts.Add(fatherName.Trim());

        if (!string.IsNullOrWhiteSpace(lastName))
            parts.Add(lastName.Trim());

        return string.Join(' ', parts);
    }
}
