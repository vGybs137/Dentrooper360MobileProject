using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Sync.Registry;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class SyncServicePathsTests
{
    [Fact]
    public void ServiceConfigPath_combines_root_and_file_name()
    {
        var path = SyncServicePaths.ServiceConfigPath(@"C:\ProgramData\Dentrooper360\SyncService");

        Assert.Equal(@"C:\ProgramData\Dentrooper360\SyncService\service-config.json", path);
    }

    [Fact]
    public void Tenant_paths_match_TenantLayout_contract()
    {
        const string root = @"C:\ProgramData\Dentrooper360\SyncService";
        const string directory = "3f1c8e2a-7b64-4d91-9c50-2a8e6f4b1d73";

        Assert.Equal(TenantLayout.TenantsIndexPath(root), SyncServicePaths.TenantsIndexPath(root));
        Assert.Equal(TenantLayout.TenantsDirectory(root), SyncServicePaths.TenantsDirectory(root));
        Assert.Equal(
            TenantLayout.TenantDirectory(root, directory),
            SyncServicePaths.TenantDirectory(root, directory));
        Assert.Equal(
            TenantLayout.TenantConfigPath(TenantLayout.TenantDirectory(root, directory)),
            SyncServicePaths.TenantConfigPath(SyncServicePaths.TenantDirectory(root, directory)));
    }
}
