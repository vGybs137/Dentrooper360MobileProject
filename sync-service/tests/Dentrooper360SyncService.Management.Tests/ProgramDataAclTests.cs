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
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
