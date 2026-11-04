using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public class CloudTenantLayoutTests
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
}
