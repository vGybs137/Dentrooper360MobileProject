using System.Text.Json;
using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Sync.FirstSync;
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
        Assert.True(CoreFirstSyncStateFiles.Exists(created.TenantDirectory));
        using (var state = JsonDocument.Parse(File.ReadAllText(SyncServicePaths.FirstSyncStatePath(created.TenantDirectory))))
        {
            Assert.Equal("pending", state.RootElement.GetProperty("status").GetString());
        }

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

        // Existing-tenant upsert must not rewrite first-sync state if already completed.
        File.WriteAllText(
            SyncServicePaths.FirstSyncStatePath(updated.TenantDirectory),
            """{"status":"completed","updated_at":"2026-01-01T00:00:00+00:00"}""" + Environment.NewLine);
        store.Upsert(new TenantUpsertRequest
        {
            CustomerId = customerId,
            Enabled = true,
            ProductId = "dentrooper360",
            Server = "sql.example",
            Database = "ClinicCore2",
            RuntimeSqlLogin = updated.Config.RuntimeSqlLogin,
            ClinicApiUrl = "https://clinic.example/v2/",
        });
        using (var state = JsonDocument.Parse(File.ReadAllText(SyncServicePaths.FirstSyncStatePath(updated.TenantDirectory))))
        {
            Assert.Equal("completed", state.RootElement.GetProperty("status").GetString());
        }

        store.Remove(customerId, deleteFiles: true);
        Assert.Empty(store.List());
        Assert.False(Directory.Exists(created.TenantDirectory));
    }

    [Fact]
    public void List_includes_on_premise_installation_customer_when_no_tenant_index_exists()
    {
        using var temp = new TempDirectory();
        new HostServiceConfigStore(temp.Path, applyAcl: false).Save(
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

        var tenant = Assert.Single(new TenantRegistryStore(temp.Path, applyAcl: false).List());

        Assert.Equal(TenantRegistration.OnPremiseProvisionalCustomerId, tenant.Index.CustomerId);
        Assert.True(tenant.IsInstallationDefault);
        Assert.True(tenant.Index.Enabled);
        Assert.Equal("sql.local", tenant.Config.Server);
        Assert.Equal("ClinicCore", tenant.Config.Database);
        Assert.Equal("sync_user", tenant.Config.RuntimeSqlLogin);
        Assert.Equal("https://clinic.example/", tenant.Config.ClinicApiUrl);
        Assert.Equal(temp.Path, tenant.TenantDirectory);
        Assert.True(tenant.RuntimeSqlSecretPresent);
        Assert.True(tenant.ClinicApiSecretPresent);
        Assert.False(File.Exists(SyncServicePaths.TenantsIndexPath(temp.Path)));
    }

    [Fact]
    public void List_uses_clinic_customer_id_for_the_on_premise_installation()
    {
        using var temp = new TempDirectory();
        var customerId = Guid.NewGuid();
        new HostServiceConfigStore(temp.Path, applyAcl: false).Save(new HostServiceConfig
        {
            DeploymentMode = HostDeploymentMode.OnPremise,
            Server = "sql.local",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user",
            ClinicCustomerId = customerId.ToString("D"),
            ProvisioningSchemaVersion = 1,
        });

        var tenant = Assert.Single(new TenantRegistryStore(temp.Path, applyAcl: false).List());

        Assert.Equal(customerId.ToString("D"), tenant.Index.CustomerId);
        Assert.True(tenant.IsInstallationDefault);
    }

    [Fact]
    public void List_does_not_invent_an_installation_customer_for_cloud_or_indexed_installs()
    {
        using var cloud = new TempDirectory();
        new HostServiceConfigStore(cloud.Path, applyAcl: false).Save(new HostServiceConfig
        {
            DeploymentMode = HostDeploymentMode.Cloud,
            Server = "sql.local",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user",
            ProvisioningSchemaVersion = 1,
        });

        Assert.Empty(new TenantRegistryStore(cloud.Path, applyAcl: false).List());

        using var indexed = new TempDirectory();
        new HostServiceConfigStore(indexed.Path, applyAcl: false).Save(new HostServiceConfig
        {
            DeploymentMode = HostDeploymentMode.OnPremise,
            Server = "sql.local",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user",
            ProvisioningSchemaVersion = 1,
        });
        TenantLayout.EnsureCloudLayout(indexed.Path);

        Assert.Empty(new TenantRegistryStore(indexed.Path, applyAcl: false).List());
    }

    [Fact]
    public void Upsert_rejects_a_directory_that_overlaps_another_tenant()
    {
        using var temp = new TempDirectory();
        TenantLayout.EnsureCloudLayout(temp.Path);
        var store = new TenantRegistryStore(temp.Path, applyAcl: false);
        var firstId = Guid.NewGuid().ToString("D");
        var secondId = Guid.NewGuid().ToString("D");

        store.Upsert(new TenantUpsertRequest
        {
            CustomerId = firstId,
            Enabled = true,
            Server = "sql.example",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user",
            ClinicApiUrl = "https://clinic.example/",
            RuntimeSqlPassword = "sql-password",
            ClinicApiKey = "clinic-key",
        });

        var overlap = Assert.Throws<InvalidOperationException>(() => store.Upsert(new TenantUpsertRequest
        {
            CustomerId = secondId,
            Enabled = true,
            Directory = firstId,
            Server = "sql.example",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user_b",
            ClinicApiUrl = "https://clinic.example/",
            RuntimeSqlPassword = "sql-password",
            ClinicApiKey = "clinic-key",
        }));
        Assert.Contains("overlaps", overlap.Message, StringComparison.OrdinalIgnoreCase);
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

    [Fact]
    public void Upsert_clears_blocked_refresh_marker_when_reauthorizing_without_touching_active_refresh_on_sql_only_save()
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
            RuntimeSqlLogin = "sync_user",
            ClinicApiUrl = "https://clinic.example/",
            RuntimeSqlPassword = "sql-password",
            ClinicApiKey = "clinic-key",
        });

        var refreshPath = SyncServicePaths.ClinicRefreshTokenPath(created.TenantDirectory);
        File.WriteAllBytes(
            refreshPath,
            System.Security.Cryptography.ProtectedData.Protect(
                System.Text.Encoding.UTF8.GetBytes(
                    $$"""{"formatVersion":2,"customerId":"{{customerId}}","productId":"dentrooper360","state":"blocked","blockedReason":"SESSION_REVOKED"}"""),
                null,
                System.Security.Cryptography.DataProtectionScope.LocalMachine));
        Assert.True(ClinicRefreshStateStore.HasBlockedOrUnreadableCredential(created.TenantDirectory));

        // Saving in Manager with unchanged Clinic fields clears a terminal block marker even while stopped.
        store.Upsert(new TenantUpsertRequest
        {
            CustomerId = customerId,
            Enabled = true,
            ProductId = "dentrooper360",
            Server = "sql.example",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user",
            ClinicApiUrl = "https://clinic.example/",
        });
        Assert.False(File.Exists(refreshPath));

        // An active refresh credential is preserved when only SQL settings change, and cleared when a new API key is saved.
        File.WriteAllBytes(
            refreshPath,
            System.Security.Cryptography.ProtectedData.Protect(
                System.Text.Encoding.UTF8.GetBytes(
                    $$"""{"formatVersion":2,"customerId":"{{customerId}}","productId":"dentrooper360","state":"active","refreshToken":"rt_active_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA"}"""),
                null,
                System.Security.Cryptography.DataProtectionScope.LocalMachine));
        Assert.False(ClinicRefreshStateStore.HasBlockedOrUnreadableCredential(created.TenantDirectory));

        store.Upsert(new TenantUpsertRequest
        {
            CustomerId = customerId,
            Enabled = true,
            ProductId = "dentrooper360",
            Server = "sql2.example",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user",
            ClinicApiUrl = "https://clinic.example/",
        });
        Assert.True(File.Exists(refreshPath));

        store.Upsert(new TenantUpsertRequest
        {
            CustomerId = customerId,
            Enabled = true,
            ProductId = "dentrooper360",
            Server = "sql2.example",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_user",
            ClinicApiUrl = "https://clinic.example/",
            ClinicApiKey = "rotated-clinic-key",
        });
        Assert.False(File.Exists(refreshPath));
    }
}
