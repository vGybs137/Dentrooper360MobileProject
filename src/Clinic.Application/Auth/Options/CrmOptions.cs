namespace Clinic.Application.Auth.Options;

public sealed class CrmOptions
{
    public const string SectionName = "Crm";

    public const string ApiKeyHeaderName = "X-Api-Key";

    public const string AlternateApiKeyHeaderName = "X_API_KEY";

    public required string BaseUrl { get; init; }

    public required string ApiKey { get; init; }
}
