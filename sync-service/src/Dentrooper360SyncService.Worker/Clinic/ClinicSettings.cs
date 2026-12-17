using Dentrooper360SyncService.Worker.Configuration;

namespace Dentrooper360SyncService.Worker.Clinic;

public sealed class ClinicSettings
{
    public const string ApiKeyEnvironmentVariableName = "X_API_KEY";

    /// <summary>
    /// Copies <c>X_API_KEY</c> into <c>Clinic:ApiKey</c> when configuration has no key.
    /// <c>Clinic__ApiKey</c> is already loaded with the other environment variables.
    /// </summary>
    public static void ApplyEnvironmentApiKey(IConfiguration configuration) =>
        ApplyEnvironmentApiKey(configuration, Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariableName));

    internal static void ApplyEnvironmentApiKey(IConfiguration configuration, string? environmentApiKey)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (!string.IsNullOrWhiteSpace(configuration["Clinic:ApiKey"]))
            return;

        if (string.IsNullOrWhiteSpace(environmentApiKey))
            return;

        configuration["Clinic:ApiKey"] = environmentApiKey;
    }

    public ClinicSettings(IConfiguration configuration)
        : this(configuration, InstalledServiceSettings.DefaultDirectory)
    {
    }

    internal ClinicSettings(IConfiguration configuration, string configDirectory)
    {
        var installed = InstalledServiceSettings.Read(configDirectory);
        BaseUrl = ClinicEndpoint.Accept(installed?.ClinicApiUrl)
            ?? ClinicEndpoint.Accept(configuration["Clinic:BaseUrl"]);
        ApiKey = InstalledServiceSettings.ReadClinicApiKey(configDirectory)
            ?? InstalledServiceSettings.NullIfWhiteSpace(configuration["Clinic:ApiKey"]);
        CustomerId = installed?.ClinicCustomerId ?? InstalledServiceSettings.TryParseGuid(configuration["Clinic:CustomerId"]);
    }

    public string? BaseUrl { get; }

    public string? ApiKey { get; }

    public Guid? CustomerId { get; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);
}
