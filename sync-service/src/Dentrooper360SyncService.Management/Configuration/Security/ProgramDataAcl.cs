using System.Security.AccessControl;
using System.Security.Principal;
using Dentrooper360SyncService.Management.Configuration.Paths;

namespace Dentrooper360SyncService.Management.Configuration.Security;

/// <summary>
/// Applies the Wizard/Tenant-Registry ACL model: Administrators and SYSTEM FullControl,
/// service account ReadAndExecute by default (or Modify when serviceWritable is true),
/// inheritance disabled.
/// </summary>
public static class ProgramDataAcl
{
    public static void Protect(
        string path,
        bool isDirectory,
        string serviceName = SyncServicePaths.WindowsServiceName,
        bool serviceWritable = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(true, false);
        var inherit = isDirectory
            ? InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit
            : InheritanceFlags.None;

        void Allow(IdentityReference identity, FileSystemRights rights)
        {
            security.AddAccessRule(new FileSystemAccessRule(
                identity,
                rights,
                inherit,
                PropagationFlags.None,
                AccessControlType.Allow));
        }

        Allow(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl);
        Allow(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl);
        Allow(
            ServiceAccountSid.ForServiceName(serviceName),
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
            fileSecurity.AddAccessRule(new FileSystemAccessRule(
                rule.IdentityReference,
                rule.FileSystemRights,
                AccessControlType.Allow));
        }

        new FileInfo(path).SetAccessControl(fileSecurity);
    }

    public static void ProtectIfExists(
        string path,
        bool isDirectory,
        string serviceName = SyncServicePaths.WindowsServiceName,
        bool serviceWritable = false)
    {
        if (isDirectory ? Directory.Exists(path) : File.Exists(path))
        {
            Protect(path, isDirectory, serviceName, serviceWritable);
        }
    }

    public static bool IsRestricted(string path, bool isDirectory, string serviceName = SyncServicePaths.WindowsServiceName)
    {
        if (isDirectory ? !Directory.Exists(path) : !File.Exists(path))
        {
            return false;
        }

        FileSystemSecurity security = isDirectory
            ? new DirectoryInfo(path).GetAccessControl()
            : new FileInfo(path).GetAccessControl();

        var rules = security.GetAccessRules(true, false, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .ToArray();

        return MatchesRestricted(rules, security.AreAccessRulesProtected, ServiceAccountSid.ForServiceName(serviceName));
    }

    internal static bool MatchesRestricted(
        IReadOnlyCollection<FileSystemAccessRule> rules,
        bool protectedFromInheritance,
        SecurityIdentifier serviceSid)
    {
        if (!protectedFromInheritance)
        {
            return false;
        }

        if (rules.Any(rule => rule.AccessControlType == AccessControlType.Deny))
        {
            return false;
        }

        var allow = rules.Where(rule => rule.AccessControlType == AccessControlType.Allow).ToArray();
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var allowed = new HashSet<SecurityIdentifier> { administrators, system, serviceSid };
        if (allow.Any(rule => rule.IdentityReference is not SecurityIdentifier sid || !allowed.Contains(sid)))
        {
            return false;
        }

        return HasRights(allow, administrators, FileSystemRights.FullControl)
            && HasRights(allow, system, FileSystemRights.FullControl)
            && HasRights(allow, serviceSid, FileSystemRights.ReadAndExecute);
    }

    private static bool HasRights(
        IEnumerable<FileSystemAccessRule> rules,
        SecurityIdentifier sid,
        FileSystemRights rights) =>
        rules.Any(rule => rule.IdentityReference.Equals(sid) && rule.FileSystemRights.HasFlag(rights));
}
