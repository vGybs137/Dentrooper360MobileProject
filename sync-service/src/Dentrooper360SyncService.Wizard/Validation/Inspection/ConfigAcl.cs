using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Inspection;

internal static class ConfigAcl
{
    public static bool IsServiceRestricted(IReadOnlyCollection<FileSystemAccessRule> rules, bool protectedFromInheritance)
    {
        return TryGetServiceSid(out var serviceSid) && Matches(rules, protectedFromInheritance, serviceSid);
    }

    internal static bool Matches(IReadOnlyCollection<FileSystemAccessRule> rules, bool protectedFromInheritance, SecurityIdentifier serviceSid)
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

    internal static bool TryGetServiceSid(out SecurityIdentifier serviceSid)
    {
        serviceSid = ServiceAccountSid.ForServiceName(CoreSql.WindowsServiceName);
        return true;
    }

    private static bool HasRights(IEnumerable<FileSystemAccessRule> rules, SecurityIdentifier sid, FileSystemRights rights) =>
        rules.Any(rule => rule.IdentityReference.Equals(sid) && rule.FileSystemRights.HasFlag(rights));
}
