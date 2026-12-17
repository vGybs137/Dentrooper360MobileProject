using Dentrooper360SyncService.Wizard;
using WixToolset.BootstrapperApplicationApi;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

[Trait("Category", "Unit")]
public sealed class LifecyclePolicyTests
{
    private static readonly Version Current = new(1, 0, 1, 0);
    private static readonly Version Older = new(1, 0, 0, 0);

    [Fact]
    public void Decision_sequence_covers_install_upgrade_repair_reconfigure_and_uninstall()
    {
        var fresh = SetupEntryPolicy.Decide(LaunchAction.Install, false, RelatedOperation.None, null, Current);
        var upgrade = SetupEntryPolicy.Decide(LaunchAction.Install, true, RelatedOperation.MajorUpgrade, Older, Current);
        var repair = SetupEntryPolicy.Decide(LaunchAction.Repair, true, RelatedOperation.None, Older, Current);
        var uninstall = SetupEntryPolicy.Decide(LaunchAction.Uninstall, true, RelatedOperation.None, Older, Current);
        var downgrade = SetupEntryPolicy.Decide(LaunchAction.Install, true, RelatedOperation.Downgrade, Current, Older);

        Assert.Equal(SetupEntry.FreshInstall, fresh);
        Assert.Equal(SetupEntry.Upgrade, upgrade);
        Assert.Equal(SetupEntry.Repair, repair);
        Assert.Equal(SetupEntry.Uninstall, uninstall);
        Assert.Equal(SetupEntry.BlockedDowngrade, downgrade);

        Assert.Equal(UpgradeSqlPath.RetestStoredLogin, UpgradeSqlPolicy.Decide(true, 2, SqlPackageState.Ready, 2));
        Assert.Equal(UpgradeSqlPath.Reprovision, UpgradeSqlPolicy.Decide(true, 1, SqlPackageState.Ready, 2));
        Assert.Equal(UpgradeSqlPath.PackageInvalid, UpgradeSqlPolicy.Decide(true, 1, SqlPackageState.NotSupplied, 0));
        Assert.Equal(RepairSqlPath.RetestStoredLogin, RepairSqlPolicy.Decide(true, true));
        Assert.Equal(RepairSqlPath.ReconfigureRequired, RepairSqlPolicy.Decide(true, false));

        var repairCompletion = MaintenanceCompletionPolicy.AfterRepair(0, true, false);
        Assert.True(repairCompletion.Succeeded);
        Assert.False(repairCompletion.DropLoginCreatedThisRun);
        Assert.False(repairCompletion.DeleteRuntimeFiles);

        var failedReconfigure = MaintenanceCompletionPolicy.AfterReconfigure(0, false);
        Assert.False(failedReconfigure.Succeeded);
        Assert.True(failedReconfigure.DropLoginCreatedThisRun);
        Assert.True(failedReconfigure.RestorePreviousConfig);
        Assert.False(failedReconfigure.DeleteRuntimeFiles);
        Assert.Contains("previous runtime SQL login", failedReconfigure.Message, StringComparison.OrdinalIgnoreCase);

        var keepLogin = MaintenanceCompletionPolicy.AfterUninstall(0, false, true);
        var dropLogin = MaintenanceCompletionPolicy.AfterUninstall(0, true, true);
        var dropFailed = MaintenanceCompletionPolicy.AfterUninstall(0, true, false);
        Assert.True(keepLogin.Succeeded);
        Assert.True(keepLogin.DeleteRuntimeFiles);
        Assert.Contains("database", keepLogin.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DROP DATABASE", keepLogin.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(dropLogin.Succeeded);
        Assert.False(dropFailed.Succeeded);
        Assert.Contains("database was not changed", dropFailed.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("OnPremise")]
    [InlineData("Cloud")]
    public void Silent_fresh_install_rejects_a_command_line_password_for_both_modes(string mode)
    {
        var arguments = new SilentArguments
        {
            DeploymentMode = mode,
            SqlServer = "sql01",
            SqlDatabase = "Core",
            ProvisioningUser = "installer_admin",
            PasswordFile = @"C:\Windows\Temp\d360-sql.txt",
            PasswordOnCommandLine = true,
        };

        var decision = SilentInstallPolicy.Decide(SetupEntry.FreshInstall, arguments, UpgradeSqlPath.RetestStoredLogin, true);

        Assert.False(decision.Succeeded);
        Assert.Equal(SilentInstallPolicy.PasswordOnCommandLineMessage, decision.Message);
        Assert.DoesNotContain("Password=", decision.Message, StringComparison.OrdinalIgnoreCase);
    }
}
