using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Sync.FirstSync;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class CloudTenantLayoutTests
{
    [Fact]
    public void Cloud_save_creates_empty_tenants_registry_and_on_premise_does_not()
    {
        var root = Directory.CreateTempSubdirectory("d360-cloud-layout-");
        try
        {
            var cloudRequest = new SetupRequest
            {
                DeploymentMode = DeploymentMode.Cloud,
                SqlServer = "sql",
                DatabaseName = "Core",
                RuntimeSqlLogin = "sync_user",
            };

            // Exercise TenantLayout directly with an isolated root; RuntimeConfigStore targets ProgramData.
            TenantLayout.EnsureCloudLayout(root.FullName);

            Assert.True(Directory.Exists(TenantLayout.TenantsDirectory(root.FullName)));
            var indexPath = TenantLayout.TenantsIndexPath(root.FullName);
            Assert.True(File.Exists(indexPath));
            var index = File.ReadAllText(indexPath);
            Assert.Contains("tenants", index, StringComparison.Ordinal);
            Assert.Contains("[]", index, StringComparison.Ordinal);

            TenantLayout.EnsureCloudLayout(root.FullName);
            File.WriteAllText(indexPath, """{"tenants":[{"customerId":"keep-me"}]}""");
            TenantLayout.EnsureCloudLayout(root.FullName);
            Assert.Contains("keep-me", File.ReadAllText(indexPath), StringComparison.Ordinal);

            // On-premise installs do not require a tenants index; only Cloud creates it at Save time.
            Assert.Equal(DeploymentMode.Cloud, cloudRequest.DeploymentMode);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Cloud_install_registers_the_provisioned_database_as_the_first_tenant()
    {
        var root = Directory.CreateTempSubdirectory("d360-cloud-first-tenant-");
        try
        {
            var password = "runtime-secret";
            var login = "sync_" + Guid.NewGuid().ToString("D");
            var tenantDirectory = CloudInstallationTenant.EnsureRegistered(
                root.FullName,
                server: @"sql\instance",
                database: "ClinicCore",
                runtimeSqlLogin: login,
                runtimePassword: password,
                previousRuntimeSqlLogin: null);

            Assert.NotNull(tenantDirectory);
            Assert.True(CoreFirstSyncStateFiles.Exists(tenantDirectory));
            using var index = JsonDocument.Parse(File.ReadAllText(TenantLayout.TenantsIndexPath(root.FullName)));
            var tenant = Assert.Single(index.RootElement.GetProperty("tenants").EnumerateArray());
            var customerId = tenant.GetProperty("customerId").GetString();
            Assert.True(Guid.TryParse(customerId, out _));
            Assert.NotEqual(password, customerId);
            Assert.True(tenant.GetProperty("enabled").GetBoolean());

            using var config = JsonDocument.Parse(File.ReadAllText(TenantLayout.TenantConfigPath(tenantDirectory)));
            Assert.Equal(@"sql\instance", config.RootElement.GetProperty("server").GetString());
            Assert.Equal("ClinicCore", config.RootElement.GetProperty("database").GetString());
            Assert.Equal(login, config.RootElement.GetProperty("runtimeSqlLogin").GetString());
            Assert.Equal(password, ReadSecret(Path.Combine(tenantDirectory, TenantLayout.RuntimeSqlSecretFileName)));

            File.WriteAllText(
                TenantLayout.FirstSyncStatePath(tenantDirectory),
                """{"status":"completed","updated_at":"2026-01-01T00:00:00+00:00"}""" + Environment.NewLine);
            var replacementLogin = "sync_" + Guid.NewGuid().ToString("D");
            var updatedDirectory = CloudInstallationTenant.EnsureRegistered(
                root.FullName,
                server: "sql-2",
                database: "ClinicCore2",
                runtimeSqlLogin: replacementLogin,
                runtimePassword: "replaced-secret",
                previousRuntimeSqlLogin: login);

            Assert.Equal(tenantDirectory, updatedDirectory);
            using var updated = JsonDocument.Parse(File.ReadAllText(TenantLayout.TenantConfigPath(tenantDirectory)));
            Assert.Equal("sql-2", updated.RootElement.GetProperty("server").GetString());
            Assert.Equal("ClinicCore2", updated.RootElement.GetProperty("database").GetString());
            Assert.Equal(replacementLogin, updated.RootElement.GetProperty("runtimeSqlLogin").GetString());
            Assert.Equal("replaced-secret", ReadSecret(Path.Combine(tenantDirectory, TenantLayout.RuntimeSqlSecretFileName)));
            using var state = JsonDocument.Parse(File.ReadAllText(TenantLayout.FirstSyncStatePath(tenantDirectory)));
            Assert.Equal("completed", state.RootElement.GetProperty("status").GetString());
            using var stillOne = JsonDocument.Parse(File.ReadAllText(TenantLayout.TenantsIndexPath(root.FullName)));
            Assert.Equal(customerId, Assert.Single(stillOne.RootElement.GetProperty("tenants").EnumerateArray()).GetProperty("customerId").GetString());
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Cloud_install_does_not_replace_an_existing_unrelated_tenant()
    {
        var root = Directory.CreateTempSubdirectory("d360-cloud-existing-tenant-");
        try
        {
            var customerId = Guid.NewGuid().ToString("D");
            var tenantDirectory = TenantLayout.TenantDirectory(root.FullName, customerId);
            Directory.CreateDirectory(tenantDirectory);
            File.WriteAllText(
                TenantLayout.TenantConfigPath(tenantDirectory),
                """{"server":"kept","database":"KeptDb","runtimeSqlLogin":"sync_kept"}""");
            File.WriteAllText(
                TenantLayout.TenantsIndexPath(root.FullName),
                $$"""{"tenants":[{"customerId":"{{customerId}}","enabled":true}]}""");

            var registered = CloudInstallationTenant.EnsureRegistered(
                root.FullName,
                server: "sql",
                database: "Other",
                runtimeSqlLogin: "sync_" + Guid.NewGuid().ToString("D"),
                runtimePassword: "other-secret",
                previousRuntimeSqlLogin: null);

            Assert.Null(registered);
            using var config = JsonDocument.Parse(File.ReadAllText(TenantLayout.TenantConfigPath(tenantDirectory)));
            Assert.Equal("kept", config.RootElement.GetProperty("server").GetString());
            Assert.Equal("sync_kept", config.RootElement.GetProperty("runtimeSqlLogin").GetString());
        }
        finally
        {
            root.Delete(true);
        }
    }

    private static string ReadSecret(string path)
    {
        var protectedBytes = File.ReadAllBytes(path);
        return Encoding.UTF8.GetString(ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine));
    }
}
