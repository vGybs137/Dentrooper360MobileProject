using System.Security.AccessControl;
using System.Security.Principal;
using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class SilentInstallTests
{
    private const string Password = "Sup3rSecret-Value";

    [Theory]
    [InlineData("OnPremise")]
    [InlineData("Cloud")]
    public void Fresh_install_requires_sql_arguments_for_both_modes(string mode)
    {
        var missing = SilentInstallPolicy.Decide(SetupEntry.FreshInstall, new SilentArguments { DeploymentMode = mode }, UpgradeSqlPath.RetestStoredLogin, true);
        var present = SilentInstallPolicy.Decide(SetupEntry.FreshInstall, Fresh(mode), UpgradeSqlPath.RetestStoredLogin, true);

        Assert.False(missing.Succeeded);
        Assert.Equal(SilentInstallPolicy.SqlArgumentsRequiredMessage, missing.Message);
        Assert.Equal(SilentStep.FreshInstall, present.Step);
        Assert.True(present.PasswordFileRequired);
    }

    [Fact]
    public void Password_on_the_command_line_is_rejected()
    {
        var decision = SilentInstallPolicy.Decide(
            SetupEntry.FreshInstall,
            Fresh("OnPremise") with { PasswordOnCommandLine = true },
            UpgradeSqlPath.RetestStoredLogin,
            true);

        Assert.False(decision.Succeeded);
        Assert.Equal(SilentInstallPolicy.PasswordOnCommandLineMessage, decision.Message);
        Assert.DoesNotContain(Password, decision.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Windows_authentication_is_rejected()
    {
        var decision = SilentInstallPolicy.Decide(
            SetupEntry.FreshInstall,
            Fresh("Cloud") with { ProvisioningAuth = "Windows" },
            UpgradeSqlPath.RetestStoredLogin,
            true);

        Assert.Equal(SilentInstallPolicy.SqlAuthenticationRequiredMessage, decision.Message);
    }

    [Fact]
    public void Upgrade_with_a_working_stored_login_does_not_require_a_password_file()
    {
        var decision = SilentInstallPolicy.Decide(SetupEntry.Upgrade, new SilentArguments(), UpgradeSqlPath.RetestStoredLogin, runtimeConnects: true);

        Assert.Equal(SilentStep.UpgradeRetest, decision.Step);
        Assert.False(decision.PasswordFileRequired);
    }

    [Fact]
    public void Upgrade_requires_a_password_file_when_the_schema_increases_or_the_stored_login_fails()
    {
        var schema = SilentInstallPolicy.Decide(SetupEntry.Upgrade, new SilentArguments(), UpgradeSqlPath.Reprovision, true);
        var connection = SilentInstallPolicy.Decide(SetupEntry.Upgrade, new SilentArguments(), UpgradeSqlPath.RetestStoredLogin, false);
        var supplied = SilentInstallPolicy.Decide(SetupEntry.Upgrade, Fresh("OnPremise"), UpgradeSqlPath.Reprovision, true);

        Assert.False(schema.Succeeded);
        Assert.False(connection.Succeeded);
        Assert.DoesNotContain(Password, connection.Message, StringComparison.Ordinal);
        Assert.Equal(SilentStep.UpgradeReprovision, supplied.Step);
        Assert.True(supplied.PasswordFileRequired);
    }

    [Fact]
    public void Repair_does_not_require_sql_arguments_when_the_secret_is_valid()
    {
        var decision = SilentInstallPolicy.Decide(SetupEntry.Repair, new SilentArguments(), UpgradeSqlPath.RetestStoredLogin, true);

        Assert.Equal(SilentStep.Repair, decision.Step);
        Assert.False(decision.PasswordFileRequired);
    }

    [Fact]
    public void Reconfigure_and_sql_login_removal_require_a_password_file()
    {
        var reconfigure = SilentInstallPolicy.Decide(SetupEntry.Reconfigure, new SilentArguments(), UpgradeSqlPath.RetestStoredLogin, true);
        var uninstall = SilentInstallPolicy.Decide(SetupEntry.Uninstall, new SilentArguments { RemoveSqlLogin = true }, UpgradeSqlPath.RetestStoredLogin, true);
        var keepLogin = SilentInstallPolicy.Decide(SetupEntry.Uninstall, new SilentArguments(), UpgradeSqlPath.RetestStoredLogin, true);

        Assert.False(reconfigure.Succeeded);
        Assert.False(uninstall.Succeeded);
        Assert.Contains("database", uninstall.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(SilentStep.Uninstall, keepLogin.Step);
        Assert.False(keepLogin.PasswordFileRequired);
    }

    [Fact]
    public void Quiet_install_of_an_existing_product_does_not_start_a_fresh_install()
    {
        var decision = SilentInstallPolicy.Decide(SetupEntry.Maintenance, Fresh("OnPremise"), UpgradeSqlPath.RetestStoredLogin, true);

        Assert.Equal(SilentInstallPolicy.AlreadyInstalledMessage, decision.Message);
    }

    [Fact]
    public void Restricted_password_file_is_read_and_deleted_without_echoing_the_password()
    {
        var path = Path.Combine(Path.GetTempPath(), "d360-sql-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, Password + "\r\n");
        RestrictToCurrentUser(path);

        var result = ProvisioningPasswordFile.ReadAndDelete(path);

        Assert.True(result.Succeeded);
        Assert.Equal(Password, result.Password);
        Assert.False(File.Exists(path));
        Assert.DoesNotContain(Password, result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void World_readable_password_file_is_rejected_and_left_in_place()
    {
        var path = Path.Combine(Path.GetTempPath(), "d360-sql-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, Password);
        var security = new FileInfo(path).GetAccessControl();
        security.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier(WellKnownSidType.WorldSid, null),
            FileSystemRights.Read,
            AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(security);
        try
        {
            var result = ProvisioningPasswordFile.ReadAndDelete(path);

            Assert.False(result.Succeeded);
            Assert.Equal("", result.Password);
            Assert.DoesNotContain(Password, result.Message, StringComparison.Ordinal);
            Assert.True(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Theory]
    [InlineData(WellKnownSidType.AuthenticatedUserSid)]
    [InlineData(WellKnownSidType.BuiltinUsersSid)]
    [InlineData(WellKnownSidType.BuiltinGuestsSid)]
    public void Password_file_with_a_broad_or_extra_reader_is_rejected(WellKnownSidType extraReader)
    {
        var path = Path.Combine(Path.GetTempPath(), "d360-sql-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, Password);
        RestrictToCurrentUser(path);
        var security = new FileInfo(path).GetAccessControl();
        security.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier(extraReader, null),
            FileSystemRights.Read,
            AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(security);
        try
        {
            var result = ProvisioningPasswordFile.ReadAndDelete(path);

            Assert.False(result.Succeeded);
            Assert.Equal("", result.Password);
            Assert.DoesNotContain(Password, result.Message, StringComparison.Ordinal);
            Assert.True(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Password_file_limited_to_the_installing_user_administrators_and_system_is_accepted()
    {
        var path = Path.Combine(Path.GetTempPath(), "d360-sql-" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllText(path, Password + "\n");
        var user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("The current user has no SID.");
        var security = new FileSecurity();
        security.SetAccessRuleProtection(true, false);
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.Read, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(security);

        var result = ProvisioningPasswordFile.ReadAndDelete(path);

        Assert.True(result.Succeeded);
        Assert.Equal(Password, result.Password);
        Assert.False(File.Exists(path));
        Assert.DoesNotContain(Password, result.Message, StringComparison.Ordinal);
    }

    private static SilentArguments Fresh(string mode) => new()
    {
        DeploymentMode = mode,
        SqlServer = "sql01",
        SqlDatabase = "Core",
        ProvisioningAuth = "Sql",
        ProvisioningUser = "installer_admin",
        PasswordFile = @"C:\Windows\Temp\d360-sql.txt",
    };

    private static void RestrictToCurrentUser(string path)
    {
        var user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("The current user has no SID.");
        var security = new FileSecurity();
        security.SetAccessRuleProtection(true, false);
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(security);
    }
}
