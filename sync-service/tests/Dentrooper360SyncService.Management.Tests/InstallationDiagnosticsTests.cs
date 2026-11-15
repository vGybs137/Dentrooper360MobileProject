using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Management.Diagnostics;
using Dentrooper360SyncService.Management.ServiceControl;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class InstallationDiagnosticsTests
{
    [Fact]
    public void Inspect_reports_missing_root_and_service()
    {
        var missingRoot = Path.Combine(Path.GetTempPath(), "Dentrooper360-Missing-" + Guid.NewGuid().ToString("N"));
        var report = new InstallationDiagnostics(missingRoot).Inspect(
            new SyncServiceStatus("Dentrooper360SyncService", SyncServiceState.NotInstalled, false, false, null, "missing"));

        Assert.Contains(report.Checks, check => check.Name == "Root directory" && !check.Passed);
        Assert.Contains(report.Checks, check => check.Name == "Windows service" && !check.Passed);
        Assert.False(report.AllCriticalPassed);
    }

    [Fact]
    public void Inspect_reports_cloud_tenants_after_registry_write()
    {
        using var temp = new TempDirectory();
        new HostServiceConfigStore(temp.Path, applyAcl: false).Save(new HostServiceConfig
        {
            DeploymentMode = HostDeploymentMode.Cloud,
            ProvisioningSchemaVersion = 1,
        });

        var customerId = Guid.NewGuid().ToString("D");
        new TenantRegistryStore(temp.Path, applyAcl: false).Upsert(new TenantUpsertRequest
        {
            CustomerId = customerId,
            Server = "sql.example",
            Database = "ClinicCore",
            RuntimeSqlLogin = "sync_login",
            ClinicApiUrl = "https://clinic.example/",
            RuntimeSqlPassword = "sql",
            ClinicApiKey = "key",
        });

        var report = new InstallationDiagnostics(temp.Path).Inspect(
            new SyncServiceStatus("Dentrooper360SyncService", SyncServiceState.Running, false, true, "Sync", null));

        Assert.Contains(report.Checks, check => check.Name == "Deployment mode" && check.Passed);
        Assert.Contains(report.Checks, check => check.Name == $"Tenant {customerId}" && check.Passed);
        Assert.Contains("Cloud", report.Format());
    }
}
