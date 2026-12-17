using Dentrooper360SyncService.Wizard;
using WixToolset.BootstrapperApplicationApi;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class MaintenanceTests
{
    private static readonly Version Current = new(1, 0, 0, 0);

    [Fact]
    public void First_launch_is_a_fresh_install()
    {
        var entry = SetupEntryPolicy.Decide(LaunchAction.Install, false, RelatedOperation.None, null, Current);

        Assert.Equal(SetupEntry.FreshInstall, entry);
    }

    [Fact]
    public void Installed_product_offers_maintenance()
    {
        var entry = SetupEntryPolicy.Decide(LaunchAction.Install, true, RelatedOperation.None, Current, Current);

        Assert.Equal(SetupEntry.Maintenance, entry);
    }

    [Fact]
    public void Older_bundle_is_an_upgrade()
    {
        var entry = SetupEntryPolicy.Decide(LaunchAction.Install, false, RelatedOperation.MajorUpgrade, new Version(0, 9, 0, 0), Current);

        Assert.Equal(SetupEntry.Upgrade, entry);
    }

    [Fact]
    public void Newer_bundle_is_blocked()
    {
        var entry = SetupEntryPolicy.Decide(LaunchAction.Install, true, RelatedOperation.Downgrade, new Version(2, 0, 0, 0), Current);

        Assert.Equal(SetupEntry.BlockedDowngrade, entry);
    }

    [Fact]
    public void Repair_and_uninstall_commands_are_honored()
    {
        Assert.Equal(SetupEntry.Repair, SetupEntryPolicy.Decide(LaunchAction.Repair, true, RelatedOperation.None, Current, Current));
        Assert.Equal(SetupEntry.Uninstall, SetupEntryPolicy.Decide(LaunchAction.Uninstall, true, RelatedOperation.None, Current, Current));
        Assert.Equal(SetupEntry.NotInstalled, SetupEntryPolicy.Decide(LaunchAction.Uninstall, false, RelatedOperation.None, null, Current));
    }

    [Fact]
    public void Unchanged_schema_retests_the_stored_login()
    {
        var path = UpgradeSqlPolicy.Decide(true, 2, SqlPackageState.Ready, 2);

        Assert.Equal(UpgradeSqlPath.RetestStoredLogin, path);
    }

    [Fact]
    public void Higher_schema_version_asks_for_provisioning_credentials()
    {
        var path = UpgradeSqlPolicy.Decide(true, 1, SqlPackageState.Ready, 2);

        Assert.Equal(UpgradeSqlPath.Reprovision, path);
    }

    [Fact]
    public void Missing_or_invalid_procedure_package_blocks_upgrade()
    {
        Assert.Equal(UpgradeSqlPath.PackageInvalid, UpgradeSqlPolicy.Decide(true, 1, SqlPackageState.NotSupplied, 0));
        Assert.Equal(UpgradeSqlPath.PackageInvalid, UpgradeSqlPolicy.Decide(true, 1, SqlPackageState.Invalid, 0));
    }

    [Fact]
    public void Missing_config_does_not_become_an_empty_connection()
    {
        Assert.Equal(UpgradeSqlPath.ConfigMissing, UpgradeSqlPolicy.Decide(false, 0, SqlPackageState.NotSupplied, 0));
        Assert.Equal(RepairSqlPath.ReconfigureRequired, RepairSqlPolicy.Decide(false, false));
        Assert.Equal(RepairSqlPath.ReconfigureRequired, RepairSqlPolicy.Decide(true, false));
    }

    [Fact]
    public void Failed_upgrade_keeps_the_stored_secret()
    {
        var completion = MaintenanceCompletionPolicy.AfterUpgrade(applyStatus: -1, runtimeVerified: false, createdLoginThisRun: false);

        Assert.False(completion.Succeeded);
        Assert.False(completion.DropLoginCreatedThisRun);
        Assert.False(completion.DeleteRuntimeFiles);
        Assert.False(completion.RestorePreviousConfig);
    }

    [Fact]
    public void Failed_reconfigure_restores_the_previous_login()
    {
        var completion = MaintenanceCompletionPolicy.AfterReconfigure(applyStatus: 0, runtimeVerified: false);

        Assert.False(completion.Succeeded);
        Assert.True(completion.DropLoginCreatedThisRun);
        Assert.True(completion.RestorePreviousConfig);
        Assert.False(completion.DeleteRuntimeFiles);
    }

    [Fact]
    public void Uninstall_removes_local_files_and_leaves_the_database()
    {
        var kept = MaintenanceCompletionPolicy.AfterUninstall(0, dropLoginRequested: false, loginDropped: true);
        var removed = MaintenanceCompletionPolicy.AfterUninstall(0, dropLoginRequested: true, loginDropped: true);

        Assert.True(kept.Succeeded);
        Assert.True(kept.DeleteRuntimeFiles);
        Assert.Contains("database", kept.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DROP DATABASE", kept.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(removed.Succeeded);
        Assert.False(MaintenanceCompletionPolicy.AfterUninstall(-1, true, false).DeleteRuntimeFiles);
    }

    [Fact]
    public void Stored_config_parses_without_requiring_the_provisioning_password()
    {
        const string Login = "sync_8f4c6d9a-2e71-4a1b-9c32-123456789abc";
        var json = $$"""
            {
              "deploymentMode": "Cloud",
              "server": "sql01",
              "database": "Core",
              "runtimeSqlLogin": "{{Login}}",
              "provisioningSchemaVersion": 3
            }
            """;

        var config = StoredServiceConfig.Parse(json, secretPresent: true);

        Assert.True(config.IsValid);
        Assert.Equal(DeploymentMode.Cloud, config.DeploymentMode);
        Assert.Equal("sql01", config.Server);
        Assert.Equal("Core", config.Database);
        Assert.Equal(Login, config.RuntimeSqlLogin);
        Assert.Equal(3, config.SchemaVersion);
        Assert.True(config.SecretPresent);
    }

    [Fact]
    public void Corrupt_config_is_not_valid()
    {
        var config = StoredServiceConfig.Parse("{", secretPresent: false);

        Assert.False(config.IsValid);
        Assert.False(config.SecretPresent);
    }
}
