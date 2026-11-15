using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class HostServiceConfigStoreTests
{
    [Fact]
    public void Save_and_TryRead_round_trip_host_settings()
    {
        using var temp = new TempDirectory();
        var store = new HostServiceConfigStore(temp.Path, applyAcl: false);

        store.Save(
            new HostServiceConfig
            {
                DeploymentMode = HostDeploymentMode.Cloud,
                Server = "",
                Database = "",
                RuntimeSqlLogin = "",
                ProvisioningSchemaVersion = 3,
                MaxConcurrentTenants = 6,
                SyncIntervalSeconds = 45,
            });

        var read = store.TryRead();
        Assert.NotNull(read);
        Assert.Equal(HostDeploymentMode.Cloud, read.DeploymentMode);
        Assert.Equal(3, read.ProvisioningSchemaVersion);
        Assert.Equal(6, read.MaxConcurrentTenants);
        Assert.Equal(45, read.SyncIntervalSeconds);
        Assert.True(File.Exists(SyncServicePaths.TenantsIndexPath(temp.Path)));
    }

    [Fact]
    public void Save_writes_optional_host_secrets()
    {
        using var temp = new TempDirectory();
        var store = new HostServiceConfigStore(temp.Path, applyAcl: false);

        store.Save(
            new HostServiceConfig
            {
                DeploymentMode = HostDeploymentMode.OnPremise,
                Server = "sql.local",
                Database = "ClinicCore",
                RuntimeSqlLogin = "sync_user",
                ProvisioningSchemaVersion = 1,
                ClinicApiUrl = "https://clinic.example/",
            },
            runtimeSqlPassword: "sql-secret",
            clinicApiKey: "api-secret");

        var read = store.TryRead();
        Assert.NotNull(read);
        Assert.Equal("sql.local", read.Server);
        Assert.True(read.RuntimeSqlSecretPresent);
        Assert.True(read.ClinicApiSecretPresent);
        Assert.Equal("sql-secret", DpapiSecretStore.ReadRuntimeSqlPassword(temp.Path));
        Assert.Equal("api-secret", DpapiSecretStore.TryReadClinicApiKey(temp.Path));
    }
}
