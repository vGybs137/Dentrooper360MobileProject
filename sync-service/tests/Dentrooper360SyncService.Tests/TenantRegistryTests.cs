using System.Text.Json;
using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Worker.Configuration.Tenant;
using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class TenantRegistryTests
{
    [Fact]
    public void File_registry_loads_enabled_tenant_from_index_and_folder()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid().ToString("D");
        root.WriteTenant(
            customerId,
            enabled: true,
            server: "sql.local",
            database: "CoreDb",
            login: "sync_user",
            productId: "PROD-1",
            clinicApiUrl: "https://clinic.example/");

        using var registry = new FileTenantRegistry(root.Path, NullLogger<FileTenantRegistry>.Instance);

        var enabled = Assert.Single(registry.GetEnabledTenants());
        Assert.Equal(customerId, enabled.CustomerId);
        Assert.Equal("PROD-1", enabled.TenantCode);
        Assert.True(enabled.Enabled);
        Assert.Equal("sql.local", enabled.Server);
        Assert.Equal("CoreDb", enabled.Database);
        Assert.Equal("sync_user", enabled.RuntimeSqlLogin);
        Assert.Equal("https://clinic.example/", enabled.ClinicApiUrl);
        Assert.Equal(Path.Combine(root.Path, "tenants", customerId), enabled.ConfigDirectory);
    }

    [Fact]
    public void File_registry_excludes_disabled_and_incomplete_tenants_from_enabled_list()
    {
        using var root = new TempTenantRoot();
        var disabledId = Guid.NewGuid().ToString("D");
        var incompleteId = Guid.NewGuid().ToString("D");
        var readyId = Guid.NewGuid().ToString("D");

        root.WriteTenant(disabledId, enabled: false, server: "sql", database: "db", login: "login");
        root.WriteTenant(incompleteId, enabled: true, server: "sql", database: "", login: "login");
        root.WriteTenant(readyId, enabled: true, server: "sql", database: "db", login: "login");

        using var registry = new FileTenantRegistry(root.Path, NullLogger<FileTenantRegistry>.Instance);

        Assert.Equal(3, registry.GetAllTenants().Count);
        var enabled = Assert.Single(registry.GetEnabledTenants());
        Assert.Equal(readyId, enabled.CustomerId);
    }

    [Fact]
    public void File_registry_skips_missing_tenant_directory()
    {
        using var root = new TempTenantRoot();
        var customerId = Guid.NewGuid().ToString("D");
        root.WriteIndex(
            [
                new
                {
                    customerId,
                    enabled = true,
                    directory = customerId,
                },
            ]);

        using var registry = new FileTenantRegistry(root.Path, NullLogger<FileTenantRegistry>.Instance);

        Assert.Empty(registry.GetAllTenants());
        Assert.Empty(registry.GetEnabledTenants());
    }

    [Fact]
    public void File_registry_skips_tenants_that_share_a_configuration_directory()
    {
        using var root = new TempTenantRoot();
        var firstId = Guid.NewGuid().ToString("D");
        var secondId = Guid.NewGuid().ToString("D");
        root.WriteTenant(firstId, enabled: true, server: "sql", database: "db", login: "login");
        root.WriteTenant(secondId, enabled: true, server: "sql", database: "db", login: "login");
        root.WriteIndex(
            [
                new { customerId = firstId, enabled = true, directory = firstId },
                new { customerId = secondId, enabled = true, directory = firstId },
            ]);

        using var registry = new FileTenantRegistry(root.Path, NullLogger<FileTenantRegistry>.Instance);

        var loaded = Assert.Single(registry.GetAllTenants());
        Assert.Equal(firstId, loaded.CustomerId);
    }

    [Fact]
    public void File_registry_reload_picks_up_new_tenant()
    {
        using var root = new TempTenantRoot();
        using var registry = new FileTenantRegistry(root.Path, NullLogger<FileTenantRegistry>.Instance);
        Assert.Empty(registry.GetEnabledTenants());

        var customerId = Guid.NewGuid().ToString("D");
        root.WriteTenant(customerId, enabled: true, server: "sql", database: "db", login: "login");

        registry.Reload();

        var enabled = Assert.Single(registry.GetEnabledTenants());
        Assert.Equal(customerId, enabled.CustomerId);
    }

    [Fact]
    public void EnsureCloudLayout_creates_empty_index_without_overwriting()
    {
        using var root = new TempTenantRoot(createLayout: false);
        TenantLayout.EnsureCloudLayout(root.Path);

        Assert.True(Directory.Exists(Path.Combine(root.Path, TenantLayout.TenantsDirectoryName)));
        Assert.True(File.Exists(TenantLayout.TenantsIndexPath(root.Path)));

        var customerId = Guid.NewGuid().ToString("D");
        root.WriteTenant(customerId, enabled: true, server: "sql", database: "db", login: "login");
        TenantLayout.EnsureCloudLayout(root.Path);

        using var registry = new FileTenantRegistry(root.Path, NullLogger<FileTenantRegistry>.Instance);
        Assert.Equal(customerId, Assert.Single(registry.GetEnabledTenants()).CustomerId);
    }

    [Fact]
    public void On_premise_registry_maps_root_service_config()
    {
        using var root = new TempTenantRoot(createLayout: false);
        var customerId = Guid.NewGuid();
        File.WriteAllText(
            Path.Combine(root.Path, InstalledServiceSettings.ConfigFileName),
            JsonSerializer.Serialize(new
            {
                deploymentMode = "OnPremise",
                server = "local\\sql",
                database = "ClinicCore",
                runtimeSqlLogin = "sync_abc",
                clinicApiUrl = "https://clinic.example/",
                clinicCustomerId = customerId.ToString("D"),
            }));

        var registry = new OnPremiseTenantRegistry(root.Path, NullLogger<OnPremiseTenantRegistry>.Instance);

        var enabled = Assert.Single(registry.GetEnabledTenants());
        Assert.Equal(customerId.ToString("D"), enabled.CustomerId);
        Assert.Equal(root.Path, enabled.ConfigDirectory);
        Assert.Equal("local\\sql", enabled.Server);
        Assert.Equal("ClinicCore", enabled.Database);
        Assert.Equal("sync_abc", enabled.RuntimeSqlLogin);
        Assert.Equal("https://clinic.example/", enabled.ClinicApiUrl);
    }

    [Fact]
    public void On_premise_registry_uses_provisional_customer_when_clinic_customer_missing()
    {
        using var root = new TempTenantRoot(createLayout: false);
        File.WriteAllText(
            Path.Combine(root.Path, InstalledServiceSettings.ConfigFileName),
            JsonSerializer.Serialize(new
            {
                deploymentMode = "OnPremise",
                server = "local\\sql",
                database = "ClinicCore",
                runtimeSqlLogin = "sync_abc",
            }));

        var registry = new OnPremiseTenantRegistry(root.Path, NullLogger<OnPremiseTenantRegistry>.Instance);

        var enabled = Assert.Single(registry.GetEnabledTenants());
        Assert.Equal("on-premise", enabled.CustomerId);
        Assert.Equal(root.Path, enabled.ConfigDirectory);
    }

    [Fact]
    public void Deployment_registry_cloud_mode_uses_file_layout()
    {
        using var root = new TempTenantRoot(createLayout: false);
        File.WriteAllText(
            Path.Combine(root.Path, InstalledServiceSettings.ConfigFileName),
            """{"deploymentMode":"Cloud"}""");

        var configuration = new ConfigurationBuilder().Build();
        var deployment = new ServiceDeployment(configuration, root.Path);
        using var registry = new DeploymentTenantRegistry(deployment, NullLoggerFactory.Instance, root.Path);

        Assert.True(File.Exists(TenantLayout.TenantsIndexPath(root.Path)));
        Assert.Empty(registry.GetEnabledTenants());

        var customerId = Guid.NewGuid().ToString("D");
        root.WriteTenant(customerId, enabled: true, server: "sql", database: "db", login: "login");
        registry.Reload();

        Assert.Equal(customerId, Assert.Single(registry.GetEnabledTenants()).CustomerId);
    }
}

internal sealed class TempTenantRoot : IDisposable
{
    public TempTenantRoot(bool createLayout = true)
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "d360-tenant-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
        if (createLayout)
        {
            TenantLayout.EnsureCloudLayout(Path);
        }
    }

    public string Path { get; }

    public void WriteIndex(object[] tenants)
    {
        var json = JsonSerializer.Serialize(new { tenants });
        File.WriteAllText(TenantLayout.TenantsIndexPath(Path), json);
    }

    public void WriteTenant(
        string customerId,
        bool enabled,
        string server,
        string database,
        string login,
        string? productId = null,
        string? clinicApiUrl = null,
        string? directoryName = null)
    {
        var folder = directoryName ?? customerId;
        var tenantDir = TenantLayout.TenantDirectory(Path, folder);
        Directory.CreateDirectory(tenantDir);

        File.WriteAllText(
            TenantLayout.TenantConfigPath(tenantDir),
            JsonSerializer.Serialize(new
            {
                server,
                database,
                runtimeSqlLogin = login,
                productId,
                clinicApiUrl,
            }));

        var indexPath = TenantLayout.TenantsIndexPath(Path);
        var existing = new List<object>();
        if (File.Exists(indexPath))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(indexPath));
            if (document.RootElement.TryGetProperty("tenants", out var tenants) && tenants.ValueKind == JsonValueKind.Array)
            {
                foreach (var tenant in tenants.EnumerateArray())
                {
                    existing.Add(JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(tenant.GetRawText())!);
                }
            }
        }

        existing.Add(new Dictionary<string, object?>
        {
            ["customerId"] = customerId,
            ["enabled"] = enabled,
            ["directory"] = folder,
            ["productId"] = productId,
        });

        File.WriteAllText(indexPath, JsonSerializer.Serialize(new { tenants = existing }));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
