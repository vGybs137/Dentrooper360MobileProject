using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Globalization;
using Dentrooper360SyncService.Worker.Configuration;

namespace Dentrooper360SyncService.Worker.Logging;

internal static class ServiceLogDirectory
{
    public static string DefaultPath { get; } =
        Path.Combine(InstalledServiceSettings.DefaultDirectory, "Logs", "Service");

    public static string Ensure()
    {
        try
        {
            Directory.CreateDirectory(DefaultPath);
            Protect(DefaultPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // Logging must not prevent service startup when the folder cannot be created or ACL'd.
            // Setup pre-creates this path with Modify for NT SERVICE\Dentrooper360SyncService.
        }

        return DefaultPath;
    }

    private static void Protect(string path)
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(true, false);
        var inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

        void Allow(IdentityReference identity, FileSystemRights rights) =>
            security.AddAccessRule(new FileSystemAccessRule(
                identity,
                rights,
                inherit,
                PropagationFlags.None,
                AccessControlType.Allow));

        Allow(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl);
        Allow(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl);
        // Service needs write/create for runtime log files (broader than ReadAndExecute used on config secrets).
        Allow(ServiceAccountSid("Dentrooper360SyncService"), FileSystemRights.Modify);

        new DirectoryInfo(path).SetAccessControl(security);
    }

    private static SecurityIdentifier ServiceAccountSid(string serviceName)
    {
        var hash = SHA1.HashData(Encoding.Unicode.GetBytes(serviceName.ToUpperInvariant()));
        var builder = new StringBuilder("S-1-5-80");
        for (var offset = 0; offset < 20; offset += 4)
        {
            builder.Append('-');
            builder.Append(BitConverter.ToUInt32(hash, offset).ToString(CultureInfo.InvariantCulture));
        }

        return new SecurityIdentifier(builder.ToString());
    }
}
