using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Sync.FirstSync;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Wizard.Provisioning.Config;

internal static class RuntimeConfigStore
{
    public static void Save(SetupRequest request, string runtimePassword, int schemaVersion)
    {
        Directory.CreateDirectory(CoreSql.ConfigDirectory);
        Directory.CreateDirectory(CoreSql.LogDirectory);
        var configPath = Path.Combine(CoreSql.ConfigDirectory, "service-config.json");
        var secretPath = Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");
        var config = JsonSerializer.Serialize(new
        {
            deploymentMode = request.DeploymentMode == DeploymentMode.Cloud ? "Cloud" : "OnPremise",
            server = request.SqlServer,
            database = request.DatabaseName,
            runtimeSqlLogin = request.RuntimeSqlLogin,
            provisioningSchemaVersion = schemaVersion,
        });
        File.WriteAllText(configPath, config);
        var protectedPassword = ProtectedData.Protect(Encoding.UTF8.GetBytes(runtimePassword), null, DataProtectionScope.LocalMachine);
        File.WriteAllBytes(secretPath, protectedPassword);
        request.RuntimeConfigWritten = true;

        string? installationTenant = null;
        if (request.DeploymentMode == DeploymentMode.Cloud)
        {
            installationTenant = CloudInstallationTenant.EnsureRegistered(
                CoreSql.ConfigDirectory,
                request.SqlServer,
                request.DatabaseName,
                request.RuntimeSqlLogin,
                runtimePassword,
                request.PreviousRuntimeSqlLogin);
        }
        else
        {
            // On-premise uses the host config directory as the single tenant root.
            CoreFirstSyncStateFiles.MarkPending(CoreSql.ConfigDirectory);
        }

        Protect(CoreSql.ConfigDirectory, isDirectory: true, serviceWritable: true);
        Protect(configPath, isDirectory: false);
        Protect(secretPath, isDirectory: false);
        ProtectIfExists(TenantLayout.FirstSyncStatePath(CoreSql.ConfigDirectory), isDirectory: false, serviceWritable: true);
        Protect(CoreSql.LogDirectory, isDirectory: true);
        EnsureServiceLogDirectory();
        ProtectCloudTenantLayoutIfPresent();
        ProtectInstallationTenant(installationTenant);
    }

    public static void UpdateSchemaVersion(int schemaVersion)
    {
        var configPath = Path.Combine(CoreSql.ConfigDirectory, "service-config.json");
        if (!File.Exists(configPath))
        {
            return;
        }

        using var document = JsonDocument.Parse(File.ReadAllText(configPath));
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            var wroteVersion = false;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.NameEquals("provisioningSchemaVersion"))
                {
                    writer.WriteNumber("provisioningSchemaVersion", schemaVersion);
                    wroteVersion = true;
                }
                else
                {
                    property.WriteTo(writer);
                }
            }

            if (!wroteVersion)
            {
                writer.WriteNumber("provisioningSchemaVersion", schemaVersion);
            }

            writer.WriteEndObject();
        }

        File.WriteAllBytes(configPath, stream.ToArray());
    }

    public static string ReadRuntimePassword()
    {
        var secretPath = Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");
        var protectedPassword = File.ReadAllBytes(secretPath);
        var password = ProtectedData.Unprotect(protectedPassword, null, DataProtectionScope.LocalMachine);
        return Encoding.UTF8.GetString(password);
    }

    public static void EnsureServiceAccess()
    {
        try
        {
            if (!Directory.Exists(CoreSql.ConfigDirectory))
            {
                return;
            }

            Directory.CreateDirectory(CoreSql.LogDirectory);
            Protect(CoreSql.ConfigDirectory, isDirectory: true, serviceWritable: true);
            ProtectIfExists(Path.Combine(CoreSql.ConfigDirectory, "service-config.json"), isDirectory: false);
            ProtectIfExists(Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin"), isDirectory: false);
            ProtectIfExists(TenantLayout.FirstSyncStatePath(CoreSql.ConfigDirectory), isDirectory: false, serviceWritable: true);
            Protect(Path.Combine(CoreSql.ConfigDirectory, "Installer"), isDirectory: true);
            Protect(CoreSql.LogDirectory, isDirectory: true);
            EnsureServiceLogDirectory();
            ProtectCloudTenantLayoutIfPresent();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Trace.TraceWarning("Service configuration access could not be updated. {0}", ex.Message);
        }
    }

    public static void EnsureInstallerLogAccess()
    {
        try
        {
            Directory.CreateDirectory(CoreSql.ConfigDirectory);
            Directory.CreateDirectory(Path.Combine(CoreSql.ConfigDirectory, "Installer"));
            Directory.CreateDirectory(CoreSql.LogDirectory);
            Protect(Path.Combine(CoreSql.ConfigDirectory, "Installer"), isDirectory: true);
            Protect(CoreSql.LogDirectory, isDirectory: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Trace.TraceWarning("Installer log directory access could not be updated. {0}", ex.Message);
        }
    }

    public static bool DeleteRuntimeFiles()
    {
        try
        {
            DeleteIfExists(Path.Combine(CoreSql.ConfigDirectory, "service-config.json"));
            DeleteIfExists(Path.Combine(CoreSql.ConfigDirectory, TenantLayout.RuntimeSqlSecretFileName));
            DeleteIfExists(Path.Combine(CoreSql.ConfigDirectory, TenantLayout.ClinicApiSecretFileName));
            DeleteIfExists(TenantLayout.ClinicRefreshTokenPath(CoreSql.ConfigDirectory));
            DeleteIfExists(TenantLayout.CoreInstallationPath(CoreSql.ConfigDirectory));
            DeleteIfExists(TenantLayout.FirstSyncStatePath(CoreSql.ConfigDirectory));
            DeleteIfExists(Path.Combine(CoreSql.ConfigDirectory, "photo-sync.state.json"));
            DeleteIfExists(TenantLayout.TenantsIndexPath(CoreSql.ConfigDirectory));
            DeleteDirectoryIfExists(TenantLayout.TenantsDirectory(CoreSql.ConfigDirectory));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void ProtectCloudTenantLayoutIfPresent()
    {
        ProtectIfExists(TenantLayout.TenantsDirectory(CoreSql.ConfigDirectory), isDirectory: true, serviceWritable: true);
        ProtectIfExists(TenantLayout.TenantsIndexPath(CoreSql.ConfigDirectory), isDirectory: false);
    }

    private static void ProtectInstallationTenant(string? tenantDirectory)
    {
        if (string.IsNullOrWhiteSpace(tenantDirectory))
        {
            return;
        }

        Protect(tenantDirectory, isDirectory: true, serviceWritable: true);
        ProtectIfExists(TenantLayout.TenantConfigPath(tenantDirectory), isDirectory: false);
        ProtectIfExists(Path.Combine(tenantDirectory, TenantLayout.RuntimeSqlSecretFileName), isDirectory: false);
        ProtectIfExists(TenantLayout.FirstSyncStatePath(tenantDirectory), isDirectory: false, serviceWritable: true);
    }

    /// <summary>
    /// Pre-create the runtime service log folder with Modify for the virtual service account.
    /// The config root is ReadAndExecute-only, so the service cannot create Logs\Service itself.
    /// </summary>
    private static void EnsureServiceLogDirectory()
    {
        var logsRoot = Path.Combine(CoreSql.ConfigDirectory, "Logs");
        Directory.CreateDirectory(CoreSql.ServiceLogDirectory);
        Protect(logsRoot, isDirectory: true, serviceWritable: true);
        Protect(CoreSql.ServiceLogDirectory, isDirectory: true, serviceWritable: true);
    }

    private static void DeleteDirectoryIfExists(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    public static RuntimeConfigBackup Capture()
    {
        return new RuntimeConfigBackup(ReadIfExists(ConfigPath()), ReadIfExists(SecretPath()));
    }

    public static void Restore(RuntimeConfigBackup backup)
    {
        Directory.CreateDirectory(CoreSql.ConfigDirectory);
        WriteOrDelete(ConfigPath(), backup.Config);
        WriteOrDelete(SecretPath(), backup.Secret);
        EnsureServiceAccess();
    }

    public static bool DeleteInstallerLogs()
    {
        try
        {
            if (!Directory.Exists(CoreSql.LogDirectory))
            {
                return true;
            }

            foreach (var file in Directory.GetFiles(CoreSql.LogDirectory))
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string ConfigPath() => Path.Combine(CoreSql.ConfigDirectory, "service-config.json");

    private static string SecretPath() => Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");

    private static byte[]? ReadIfExists(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    private static void WriteOrDelete(string path, byte[]? content)
    {
        if (content is null)
        {
            DeleteIfExists(path);
            return;
        }

        File.WriteAllBytes(path, content);
    }

    internal static void ApplyAccess(string path, bool isDirectory, bool serviceWritable = false) =>
        Protect(path, isDirectory, serviceWritable);

    private static void ProtectIfExists(string path, bool isDirectory, bool serviceWritable = false)
    {
        if (isDirectory ? Directory.Exists(path) : File.Exists(path))
        {
            Protect(path, isDirectory, serviceWritable);
        }
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void Protect(string path, bool isDirectory, bool serviceWritable = false)
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(true, false);
        var inherit = isDirectory
            ? InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit
            : InheritanceFlags.None;
        void Allow(IdentityReference identity, FileSystemRights rights)
        {
            security.AddAccessRule(new FileSystemAccessRule(identity, rights, inherit, PropagationFlags.None, AccessControlType.Allow));
        }

        Allow(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl);
        Allow(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl);
        Allow(
            ServiceAccountSid.ForServiceName(CoreSql.WindowsServiceName),
            serviceWritable ? FileSystemRights.Modify : FileSystemRights.ReadAndExecute);

        if (isDirectory)
        {
            new DirectoryInfo(path).SetAccessControl(security);
            return;
        }

        var fileSecurity = new FileSecurity();
        fileSecurity.SetAccessRuleProtection(true, false);
        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            fileSecurity.AddAccessRule(new FileSystemAccessRule(rule.IdentityReference, rule.FileSystemRights, AccessControlType.Allow));
        }

        new FileInfo(path).SetAccessControl(fileSecurity);
    }
}
