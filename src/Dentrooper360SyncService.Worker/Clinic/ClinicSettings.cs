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
        TimeZoneId = InstalledServiceSettings.NullIfWhiteSpace(configuration["Clinic:TimeZoneId"]);
        ClinicTimeZone = ResolveTimeZone(TimeZoneId);
    }

    public string? BaseUrl { get; }

    public string? ApiKey { get; }

    public Guid? CustomerId { get; }

    public string? TimeZoneId { get; }

    public TimeZoneInfo? ClinicTimeZone { get; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);

    private static string? FirstNonEmpty(string? preferred, string? fallback) =>
        InstalledServiceSettings.NullIfWhiteSpace(preferred)
        ?? InstalledServiceSettings.NullIfWhiteSpace(fallback);

    private static TimeZoneInfo? ResolveTimeZone(string? timeZoneId) =>
        timeZoneId is not null && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone)
            ? timeZone
            : null;
}
