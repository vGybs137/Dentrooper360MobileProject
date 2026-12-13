namespace Clinic.Application.Security.Options;

public sealed class CrmOptions
{
    public const string SectionName = "Crm";

    public const string ApiKeyHeaderName = "X-Api-Key";

    public const string AlternateApiKeyHeaderName = "X_API_KEY";

    /// <summary>
    /// Environment variable that supplies <see cref="ApiKey"/> when configuration has none.
    /// <c>Crm__ApiKey</c> is also accepted, the same way as <c>ConnectionStrings__DefaultConnection</c>.
    /// </summary>
    public const string ApiKeyEnvironmentVariableName = AlternateApiKeyHeaderName;

    /// <summary>
    /// Header sent on outbound calls to the CRM.
    /// </summary>
    public const string PlatformApiKeyHeaderName = "X-Platform-Api-Key";

    public required string BaseUrl { get; init; }

    public required string ApiKey { get; set; }
}
