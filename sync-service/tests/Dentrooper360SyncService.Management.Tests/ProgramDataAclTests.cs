using System.Security.AccessControl;
using System.Security.Principal;
using Dentrooper360SyncService.Management.Configuration.Security;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class ProgramDataAclTests
{
    [Fact]
    public void Protect_restricts_directory_to_admins_system_and_service()
    {
        if (!IsAdministrator())
        {
            return;
        }

        using var temp = new TempDirectory();
        var filePath = Path.Combine(temp.Path, "sample.txt");
        File.WriteAllText(filePath, "ok");

        ProgramDataAcl.Protect(temp.Path, isDirectory: true);
        ProgramDataAcl.Protect(filePath, isDirectory: false);

        Assert.True(ProgramDataAcl.IsRestricted(temp.Path, isDirectory: true));
        Assert.True(ProgramDataAcl.IsRestricted(filePath, isDirectory: false));
        AssertServiceRights(temp.Path, isDirectory: true, FileSystemRights.ReadAndExecute, expectModify: false);
        AssertServiceRights(filePath, isDirectory: false, FileSystemRights.ReadAndExecute, expectModify: false);
    }

    [Fact]
    public void Protect_serviceWritable_grants_modify_and_remains_restricted()
    {
        if (!IsAdministrator())
        {
            return;
        }

        using var temp = new TempDirectory();
        var statePath = Path.Combine(temp.Path, "first-sync.state.json");
        File.WriteAllText(statePath, "{}");

        ProgramDataAcl.Protect(temp.Path, isDirectory: true, serviceWritable: true);
        ProgramDataAcl.Protect(statePath, isDirectory: false, serviceWritable: true);

        Assert.True(ProgramDataAcl.IsRestricted(temp.Path, isDirectory: true));
        Assert.True(ProgramDataAcl.IsRestricted(statePath, isDirectory: false));
        AssertServiceRights(temp.Path, isDirectory: true, FileSystemRights.Modify, expectModify: true);
        AssertServiceRights(statePath, isDirectory: false, FileSystemRights.Modify, expectModify: true);
    }

    [Fact]
    public void MatchesRestricted_accepts_modify_for_service_account()
    {
        var serviceSid = ServiceAccountSid.ForServiceName("Dentrooper360SyncService");
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var rules = new FileSystemAccessRule[]
        {
            new(administrators, FileSystemRights.FullControl, AccessControlType.Allow),
            new(system, FileSystemRights.FullControl, AccessControlType.Allow),
            new(serviceSid, FileSystemRights.Modify, AccessControlType.Allow),
        };

        Assert.True(ProgramDataAcl.MatchesRestricted(rules, protectedFromInheritance: true, serviceSid));
    }

    private static void AssertServiceRights(
        string path,
        bool isDirectory,
        FileSystemRights expected,
        bool expectModify)
    {
        FileSystemSecurity security = isDirectory
            ? new DirectoryInfo(path).GetAccessControl()
            : new FileInfo(path).GetAccessControl();
        var serviceSid = ServiceAccountSid.ForServiceName("Dentrooper360SyncService");
        var rule = security.GetAccessRules(true, false, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Single(item =>
                item.IdentityReference.Equals(serviceSid)
                && item.AccessControlType == AccessControlType.Allow);

        Assert.True(rule.FileSystemRights.HasFlag(expected));
        Assert.Equal(expectModify, rule.FileSystemRights.HasFlag(FileSystemRights.Modify));
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
