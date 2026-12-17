using Dentrooper360SyncService.Sync.Registry;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Worker.Configuration.Tenant;

/// <summary>
/// Maps the legacy single-tenant root ProgramData layout into one registry entry.
/// Used when deployment mode is OnPremise and no cloud tenants.json is present.
/// </summary>
public sealed class OnPremiseTenantRegistry : ITenantRegistry
{
    private readonly string _rootDirectory;
    private readonly ILogger<OnPremiseTenantRegistry> _logger;
    private readonly object _gate = new();

    private IReadOnlyList<TenantRegistration> _all = [];
    private IReadOnlyList<TenantRegistration> _enabled = [];

    public OnPremiseTenantRegistry(string rootDirectory, ILogger<OnPremiseTenantRegistry> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentNullException.ThrowIfNull(logger);

        _rootDirectory = rootDirectory;
        _logger = logger;
        Reload();
    }

    public IReadOnlyList<TenantRegistration> GetEnabledTenants()
    {
        lock (_gate)
        {
            return _enabled;
        }
    }

    public IReadOnlyList<TenantRegistration> GetAllTenants()
    {
        lock (_gate)
        {
            return _all;
        }
    }

    public void Reload()
    {
        lock (_gate)
        {
            var registration = TryLoad();
            _all = registration is null ? [] : [registration];
            _enabled = registration is { Enabled: true, HasDatabaseConfiguration: true }
                ? _all
                : [];

            _logger.LogInformation(
                "On-premise tenant registry loaded {TenantCount} tenant(s) from {RootDirectory}.",
                _all.Count,
                _rootDirectory);
        }
    }

    private TenantRegistration? TryLoad()
    {
        InstalledServiceSettings? installed;
        try
        {
            installed = InstalledServiceSettings.Read(_rootDirectory);
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(exception, "On-premise service configuration could not be read from {RootDirectory}.", _rootDirectory);
            return null;
        }

        if (installed is null)
        {
            _logger.LogDebug("No installed service configuration at {RootDirectory}.", _rootDirectory);
            return null;
        }

        var customerId = installed.ClinicCustomerId?.ToString("D");
        if (string.IsNullOrWhiteSpace(customerId))
        {
            // License validation supplies the real customer id at Worker startup.
            // Keep a stable provisional key so the single root layout remains addressable.
            customerId = TenantRegistration.OnPremiseProvisionalCustomerId;
            _logger.LogDebug(
                "On-premise configuration has no ClinicCustomerId. Using provisional customer id {CustomerId}.",
                customerId);
        }

        var registration = new TenantRegistration(
            customerId,
            customerId,
            Enabled: true,
            _rootDirectory,
            installed.Server,
            installed.Database,
            installed.RuntimeSqlLogin,
            installed.ClinicApiUrl);

        if (!registration.HasDatabaseConfiguration)
        {
            _logger.LogWarning(
                "On-premise configuration at {RootDirectory} is missing Server, Database, or RuntimeSqlLogin.",
                _rootDirectory);
        }

        return registration;
    }
}
