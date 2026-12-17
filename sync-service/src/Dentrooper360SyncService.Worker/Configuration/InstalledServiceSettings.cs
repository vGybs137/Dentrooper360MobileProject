using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

[assembly: SupportedOSPlatform("windows")]

namespace Dentrooper360SyncService.Worker.Configuration;

public sealed record InstalledServiceSettings(
    ServiceDeploymentMode Mode,
    string Server,
    string Database,
    string RuntimeSqlLogin,
    string? ClinicApiUrl = null,
    Guid? ClinicCustomerId = null,
    int? MaxConcurrentTenants = null,
    int? SyncIntervalSeconds = null)
{
    public const string DefaultDirectory = @"C:\ProgramData\Dentrooper360\SyncService";
    public const string ConfigFileName = "service-config.json";
    public const string SecretFileName = "runtime-sql-secret.bin";
    public const string ClinicApiSecretFileName = "clinic-api-secret.bin";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static string ConfigPath(string directory) => Path.Combine(directory, ConfigFileName);

    public static InstalledServiceSettings? Read(string directory)
    {
        var path = ConfigPath(directory);
        if (!File.Exists(path))
        {
            return null;
        }

        InstalledServiceConfigDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<InstalledServiceConfigDto>(File.ReadAllText(path), JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new InvalidOperationException("The installed service configuration could not be read.", ex);
        }

        if (dto is null || !TryParseMode(dto.DeploymentMode, out var mode))
        {
            throw new InvalidOperationException(
                "The installed service configuration does not contain a deployment mode of OnPremise or Cloud.");
        }

        return new InstalledServiceSettings(
            mode,
            dto.Server ?? "",
            dto.Database ?? "",
            dto.RuntimeSqlLogin ?? "",
            NullIfWhiteSpace(dto.ClinicApiUrl),
            TryParseGuid(dto.ClinicCustomerId),
            dto.MaxConcurrentTenants is int max && max > 0 ? max : null,
            dto.SyncIntervalSeconds is int seconds && seconds > 0 ? seconds : null);
    }

    public static string ReadRuntimePassword(string directory)
    {
        var path = Path.Combine(directory, SecretFileName);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException("The runtime SQL secret is missing.");
        }

        try
        {
            var protectedPassword = File.ReadAllBytes(path);
            var password = ProtectedData.Unprotect(protectedPassword, null, DataProtectionScope.LocalMachine);
            return Encoding.UTF8.GetString(password);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            throw new InvalidOperationException("The runtime SQL secret could not be read.", ex);
        }
    }

    public static string? ReadClinicApiKey(string directory)
    {
        var path = Path.Combine(directory, ClinicApiSecretFileName);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var protectedKey = File.ReadAllBytes(path);
            var apiKey = ProtectedData.Unprotect(protectedKey, null, DataProtectionScope.LocalMachine);
            var value = Encoding.UTF8.GetString(apiKey);
            return NullIfWhiteSpace(value);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            throw new InvalidOperationException("The clinic API secret could not be read.", ex);
        }
    }

    public static bool TryParseMode(string? value, out ServiceDeploymentMode mode)
    {
        if (value?.Equals("Cloud", StringComparison.OrdinalIgnoreCase) is true)
        {
            mode = ServiceDeploymentMode.Cloud;
            return true;
        }

        if (value?.Equals("OnPremise", StringComparison.OrdinalIgnoreCase) is true)
        {
            mode = ServiceDeploymentMode.OnPremise;
            return true;
        }

        mode = ServiceDeploymentMode.OnPremise;
        return false;
    }

    internal static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static Guid? TryParseGuid(string? value)
    {
        if (!Guid.TryParse(value, out var parsed) || parsed == Guid.Empty)
        {
            return null;
        }

        return parsed;
    }
}
