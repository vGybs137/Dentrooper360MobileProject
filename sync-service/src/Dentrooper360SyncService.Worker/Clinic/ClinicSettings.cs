using Dentrooper360SyncService.Configuration;

namespace Dentrooper360SyncService.Clinic;

public sealed class ClinicSettings
{
    public ClinicSettings(IConfiguration configuration)
        : this(configuration, InstalledServiceSettings.DefaultDirectory)
    {
    }

    internal ClinicSettings(IConfiguration configuration, string configDirectory)
    {
        var installed = InstalledServiceSettings.Read(configDirectory);
        BaseUrl = FirstNonEmpty(installed?.ClinicApiUrl, configuration["Clinic:BaseUrl"]);
        ApiKey = FirstNonEmpty(
            InstalledServiceSettings.ReadClinicApiKey(configDirectory),
            configuration["Clinic:ApiKey"]);
        CustomerId = installed?.ClinicCustomerId ?? InstalledServiceSettings.TryParseGuid(configuration["Clinic:CustomerId"]);
    }

    public string? BaseUrl { get; }

    public string? ApiKey { get; }

    public Guid? CustomerId { get; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);

    private static string? FirstNonEmpty(string? preferred, string? fallback) =>
        InstalledServiceSettings.NullIfWhiteSpace(preferred)
        ?? InstalledServiceSettings.NullIfWhiteSpace(fallback);
}
