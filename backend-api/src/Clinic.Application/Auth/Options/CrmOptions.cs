namespace Clinic.Application.Auth.Options;

public sealed class CrmOptions
{
    public const string SectionName = "Crm";

    public const string ApiKeyHeaderName = "X-Api-Key";

    public const string AlternateApiKeyHeaderName = "X_API_KEY";

    /// <summary>
    /// Header sent on outbound calls to the CRM.
    /// </summary>
    public const string PlatformApiKeyHeaderName = "X-Platform-Api-Key";

    public required string BaseUrl { get; init; }

    public required string ApiKey { get; init; }
}
