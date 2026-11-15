using System.Security.Cryptography;
using System.Text;
using Dentrooper360SyncService.Management.Configuration.Paths;

namespace Dentrooper360SyncService.Management.Configuration.Security;

public static class DpapiSecretStore
{
    public static void WriteRuntimeSqlPassword(
        string directory,
        string password,
        string serviceName = SyncServicePaths.WindowsServiceName,
        bool applyAcl = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        WriteSecret(SyncServicePaths.RuntimeSqlSecretPath(directory), password, serviceName, applyAcl);
    }

    public static void WriteClinicApiKey(
        string directory,
        string apiKey,
        string serviceName = SyncServicePaths.WindowsServiceName,
        bool applyAcl = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        WriteSecret(SyncServicePaths.ClinicApiSecretPath(directory), apiKey, serviceName, applyAcl);
    }

    public static bool RuntimeSqlSecretExists(string directory) =>
        File.Exists(SyncServicePaths.RuntimeSqlSecretPath(directory));

    public static bool ClinicApiSecretExists(string directory) =>
        File.Exists(SyncServicePaths.ClinicApiSecretPath(directory));

    public static string ReadRuntimeSqlPassword(string directory)
    {
        return ReadSecret(SyncServicePaths.RuntimeSqlSecretPath(directory), "runtime SQL secret");
    }

    public static string? TryReadClinicApiKey(string directory)
    {
        var path = SyncServicePaths.ClinicApiSecretPath(directory);
        if (!File.Exists(path))
        {
            return null;
        }

        return ReadSecret(path, "clinic API secret");
    }

    private static void WriteSecret(string path, string plaintext, string serviceName, bool applyAcl)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var protectedBytes = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(plaintext),
            null,
            DataProtectionScope.LocalMachine);
        File.WriteAllBytes(path, protectedBytes);
        if (applyAcl)
        {
            ProgramDataAcl.Protect(path, isDirectory: false, serviceName);
        }
    }

    private static string ReadSecret(string path, string label)
    {
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"The {label} is missing.");
        }

        try
        {
            var protectedBytes = File.ReadAllBytes(path);
            var plaintext = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine);
            return Encoding.UTF8.GetString(plaintext);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            throw new InvalidOperationException($"The {label} could not be read.", ex);
        }
    }
}
