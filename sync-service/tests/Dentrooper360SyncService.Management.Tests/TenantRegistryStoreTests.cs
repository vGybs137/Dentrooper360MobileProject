using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Sync.Registry;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class TenantRegistryStoreTests
{
    [Fact]
    public void Upsert_List_SetEnabled_and_Remove_manage_cloud_tenants()
    {
        using var temp = new TempDirectory();
        TenantLayout.EnsureCloudLayout(temp.Path);
        var store = new TenantRegistryStore(temp.Path, applyAcl: false);
        var customerId = Guid.NewGuid().ToString("D");

        var created = store.Upsert(new TenantUpsertRequest
        {
            CustomerId = customerId,
            Enabled = true,
            ProductId = "dentrooper360",
            Server = "sql.example",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_" + customerId[..8],
            ClinicApiUrl = "https://clinic.example/",
            RuntimeSqlPassword = "sql-password",
            ClinicApiKey = "clinic-key",
        });

        Assert.Equal(customerId, created.Index.CustomerId);
        Assert.True(created.RuntimeSqlSecretPresent);
        Assert.True(created.ClinicApiSecretPresent);
        Assert.True(File.Exists(SyncServicePaths.TenantConfigPath(created.TenantDirectory)));

        store.SetEnabled(customerId, enabled: false);
        var listed = Assert.Single(store.List());
        Assert.False(listed.Index.Enabled);

        store.Upsert(new TenantUpsertRequest
        {
            CustomerId = customerId,
            Enabled = true,
            ProductId = "dentrooper360",
            Server = "sql.example",
            Database = "ClinicCore2",
            RuntimeSqlLogin = listed.Config.RuntimeSqlLogin,
            ClinicApiUrl = "https://clinic.example/v2/",
        });

        var updated = Assert.Single(store.List());
        Assert.Equal("ClinicCore2", updated.Config.Database);
        Assert.Equal("https://clinic.example/v2/", updated.Config.ClinicApiUrl);
        Assert.Equal("sql-password", DpapiSecretStore.ReadRuntimeSqlPassword(updated.TenantDirectory));

        store.Remove(customerId, deleteFiles: true);
        Assert.Empty(store.List());
        Assert.False(Directory.Exists(created.TenantDirectory));
    }

    [Fact]
    public void Upsert_rejects_invalid_customer_id()
    {
        using var temp = new TempDirectory();
        var store = new TenantRegistryStore(temp.Path, applyAcl: false);

        Assert.Throws<ArgumentException>(() => store.Upsert(new TenantUpsertRequest
        {
            CustomerId = "not-a-guid",
            Server = "sql",
            Database = "db",
            RuntimeSqlLogin = "login",
            ClinicApiUrl = "https://clinic.example/",
            RuntimeSqlPassword = "x",
            ClinicApiKey = "y",
        }));
    }
}
