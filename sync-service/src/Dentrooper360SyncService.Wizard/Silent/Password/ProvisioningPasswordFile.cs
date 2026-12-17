using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Silent.Password;

internal static class ProvisioningPasswordFile
{
    public static PasswordReadResult ReadAndDelete(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
        {
            return Fail("Enter an absolute path for SQL_PROVISIONING_PASSWORD_FILE.");
        }

        if (!File.Exists(path))
        {
            return Fail("The provisioning password file was not found.");
        }

        if (!IsRestricted(path))
        {
            return Fail("The provisioning password file must be readable only by the installing user, Administrators, and SYSTEM.");
        }

        string password;
        try
        {
            password = File.ReadAllText(path).TrimEnd('\r', '\n');
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("The provisioning password file could not be read.");
        }

        if (password.Length == 0)
        {
            return Fail("The provisioning password file is empty.");
        }

        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("The provisioning password file could not be deleted.");
        }

        return new PasswordReadResult(true, password, "");
    }

    private static bool IsRestricted(string path)
    {
        FileSystemSecurity security;
        try
        {
            security = new FileInfo(path).GetAccessControl();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PrivilegeNotHeldException)
        {
            return false;
        }

        var world = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
        var authenticated = new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null);
        var currentUser = WindowsIdentity.GetCurrent().User;
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var permitted = new HashSet<SecurityIdentifier> { administrators, system };
        if (currentUser is not null)
        {
            permitted.Add(currentUser);
        }

        var allow = security.GetAccessRules(true, true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Where(rule => rule.AccessControlType == AccessControlType.Allow)
            .ToArray();
        if (allow.Length == 0)
        {
            return false;
        }

        foreach (var rule in allow)
        {
            if (rule.IdentityReference is not SecurityIdentifier sid
                || sid.Equals(world)
                || sid.Equals(users)
                || sid.Equals(authenticated)
                || !permitted.Contains(sid))
            {
                return false;
            }
        }

        return true;
    }

    private static PasswordReadResult Fail(string message) => new(false, "", message);
}
