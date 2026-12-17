using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Worker.Configuration.Tenant;

/// <summary>
/// Selects the cloud file registry or on-premise root-layout adapter based on deployment mode.
/// Cloud always uses tenants.json. Install registers the provisioned database as the first tenant.
/// On-premise uses the root layout unless a cloud-style index is already present.
/// </summary>
public sealed class DeploymentTenantRegistry : ITenantRegistry, IDisposable
{
    private readonly ITenantRegistry _inner;
    private readonly IDisposable? _disposable;

    public DeploymentTenantRegistry(
        ServiceDeployment deployment,
        ILoggerFactory loggerFactory,
        string? rootDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(deployment);
        ArgumentNullException.ThrowIfNull(loggerFactory);

        var root = string.IsNullOrWhiteSpace(rootDirectory)
            ? InstalledServiceSettings.DefaultDirectory
            : rootDirectory;

        if (deployment.Mode == ServiceDeploymentMode.Cloud)
        {
            TenantLayout.EnsureCloudLayout(root);
            var fileRegistry = new FileTenantRegistry(root, loggerFactory.CreateLogger<FileTenantRegistry>());
            _inner = fileRegistry;
            _disposable = fileRegistry;
            return;
        }

        if (File.Exists(TenantLayout.TenantsIndexPath(root)))
        {
            var fileRegistry = new FileTenantRegistry(root, loggerFactory.CreateLogger<FileTenantRegistry>());
            _inner = fileRegistry;
            _disposable = fileRegistry;
            return;
        }

        _inner = new OnPremiseTenantRegistry(root, loggerFactory.CreateLogger<OnPremiseTenantRegistry>());
    }

    internal DeploymentTenantRegistry(ITenantRegistry inner)
    {
        _inner = inner;
    }

    public IReadOnlyList<TenantRegistration> GetEnabledTenants() => _inner.GetEnabledTenants();

    public IReadOnlyList<TenantRegistration> GetAllTenants() => _inner.GetAllTenants();

    public void Reload() => _inner.Reload();

    public void Dispose() => _disposable?.Dispose();
}
