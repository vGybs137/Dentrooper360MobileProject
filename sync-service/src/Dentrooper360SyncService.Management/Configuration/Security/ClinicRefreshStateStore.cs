using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Management.Configuration.Paths;

namespace Dentrooper360SyncService.Management.Configuration.Security;

/// <summary>
/// Inspects and clears persisted Core refresh terminal-block markers when an operator saves
/// tenant or host Clinic configuration in the Manager (even while the Windows Service is stopped).
/// </summary>
public static class ClinicRefreshStateStore
{
    private const string BlockedState = "blocked";

    public static bool HasBlockedOrUnreadableCredential(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        var path = SyncServicePaths.ClinicRefreshTokenPath(directory);
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var protectedBytes = File.ReadAllBytes(path);
            var json = Encoding.UTF8.GetString(
                ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine));
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return true;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "state", StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String
                    && string.Equals(property.Value.GetString(), BlockedState, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            return true;
        }
    }

    public static string? TryReadActiveRefreshToken(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || HasBlockedOrUnreadableCredential(directory))
        {
            return null;
        }

        var path = SyncServicePaths.ClinicRefreshTokenPath(directory);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var protectedBytes = File.ReadAllBytes(path);
            var json = Encoding.UTF8.GetString(
                ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine));
            using var document = JsonDocument.Parse(json);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if ((string.Equals(property.Name, "refresh_token", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(property.Name, "refreshToken", StringComparison.OrdinalIgnoreCase))
                    && property.Value.ValueKind == JsonValueKind.String)
                {
                    var token = property.Value.GetString();
                    return string.IsNullOrWhiteSpace(token) ? null : token.Trim();
                }
            }

            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            return null;
        }
    }

    public static bool ResetIfBlockedOrChanged(string directory, bool clinicSettingsChanged)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return false;
        }

        var path = SyncServicePaths.ClinicRefreshTokenPath(directory);
        if (!File.Exists(path))
        {
            return false;
        }

        if (!clinicSettingsChanged && !HasBlockedOrUnreadableCredential(directory))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }
}
