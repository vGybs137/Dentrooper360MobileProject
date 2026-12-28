using System.Text.Json;
using Dentrooper360SyncService.Sync.Registry;

namespace Dentrooper360SyncService.Worker.Configuration.Tenant;

/// <summary>
/// Loads cloud tenants from tenants.json and per-tenant tenant-config.json folders.
/// Hot-reloads when the index or tenant config files change.
/// </summary>
public sealed class FileTenantRegistry : ITenantRegistry, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _rootDirectory;
    private readonly ILogger<FileTenantRegistry> _logger;
    private readonly object _gate = new();
    private readonly FileSystemWatcher? _indexWatcher;
    private readonly FileSystemWatcher? _tenantsWatcher;

    private IReadOnlyList<TenantRegistration> _all = [];
    private IReadOnlyList<TenantRegistration> _enabled = [];
    private bool _disposed;

    public FileTenantRegistry(string rootDirectory, ILogger<FileTenantRegistry> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentNullException.ThrowIfNull(logger);

        _rootDirectory = rootDirectory;
        _logger = logger;

        ReloadUnlocked();

        try
        {
            Directory.CreateDirectory(TenantLayout.TenantsDirectory(_rootDirectory));

            _indexWatcher = CreateWatcher(_rootDirectory, TenantLayout.TenantsIndexFileName);
            _tenantsWatcher = CreateWatcher(TenantLayout.TenantsDirectory(_rootDirectory), TenantLayout.TenantConfigFileName);
            _tenantsWatcher.IncludeSubdirectories = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(
                exception,
                "Tenant registry file watchers could not be started under {RootDirectory}. Call Reload to refresh.",
                _rootDirectory);
        }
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
            ReloadUnlocked();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _indexWatcher?.Dispose();
        _tenantsWatcher?.Dispose();
    }

    private FileSystemWatcher CreateWatcher(string path, string filter)
    {
        var watcher = new FileSystemWatcher(path)
        {
            Filter = filter,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size,
            EnableRaisingEvents = true,
        };

        watcher.Changed += OnFileChanged;
        watcher.Created += OnFileChanged;
        watcher.Deleted += OnFileChanged;
        watcher.Renamed += OnFileRenamed;
        return watcher;
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e) => ReloadSafely();

    private void OnFileRenamed(object sender, RenamedEventArgs e) => ReloadSafely();

    private void ReloadSafely()
    {
        try
        {
            // Brief delay so writers can finish flushing.
            Thread.Sleep(50);
            Reload();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Tenant registry reload failed. Keeping the previous snapshot.");
        }
    }

    private void ReloadUnlocked()
    {
        var loaded = LoadFromDisk();
        _all = loaded;
        _enabled = loaded.Where(tenant => tenant.Enabled && tenant.HasDatabaseConfiguration).ToArray();

        _logger.LogInformation(
            "Tenant registry loaded {TenantCount} tenant(s) from {RootDirectory} ({EnabledCount} enabled).",
            _all.Count,
            _rootDirectory,
            _enabled.Count);
    }

    private IReadOnlyList<TenantRegistration> LoadFromDisk()
    {
        var indexPath = TenantLayout.TenantsIndexPath(_rootDirectory);
        if (!File.Exists(indexPath))
        {
            _logger.LogDebug("Tenant index {IndexPath} is missing. Registry is empty.", indexPath);
            return [];
        }

        TenantIndexDto? index;
        try
        {
            index = JsonSerializer.Deserialize<TenantIndexDto>(File.ReadAllText(indexPath), JsonOptions);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(exception, "Tenant index {IndexPath} could not be read. Keeping the previous snapshot.", indexPath);
            return _all;
        }

        var entries = index?.Tenants;
        if (entries is null || entries.Count == 0)
        {
            return [];
        }

        var results = new List<TenantRegistration>(entries.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedDirectories = new List<string>();

        foreach (var entry in entries)
        {
            var registration = TryMapEntry(entry, seen, usedDirectories);
            if (registration is not null)
            {
                results.Add(registration);
                usedDirectories.Add(registration.ConfigDirectory);
            }
        }

        return results;
    }

    private TenantRegistration? TryMapEntry(
        TenantIndexEntryDto entry,
        HashSet<string> seen,
        List<string> usedDirectories)
    {
        var customerId = InstalledServiceSettings.NullIfWhiteSpace(entry.CustomerId);
        if (customerId is null)
        {
            _logger.LogWarning("Skipping tenant index entry without a customer id.");
            return null;
        }

        if (!seen.Add(customerId))
        {
            _logger.LogWarning("Skipping duplicate tenant index entry for customer {CustomerId}.", customerId);
            return null;
        }

        var directoryName = InstalledServiceSettings.NullIfWhiteSpace(entry.Directory) ?? customerId;
        var tenantDirectory = TenantLayout.ResolveTenantDirectory(_rootDirectory, directoryName);
        if (usedDirectories.Any(existing => TenantLayout.DirectoriesOverlap(existing, tenantDirectory)))
        {
            _logger.LogWarning(
                "Skipping customer {CustomerId}: tenant directory {TenantDirectory} overlaps another tenant.",
                customerId,
                tenantDirectory);
            return null;
        }

        if (!Directory.Exists(tenantDirectory))
        {
            _logger.LogWarning(
                "Skipping customer {CustomerId}: tenant directory {TenantDirectory} does not exist.",
                customerId,
                tenantDirectory);
            return null;
        }

        var configPath = TenantLayout.TenantConfigPath(tenantDirectory);
        if (!File.Exists(configPath))
        {
            _logger.LogWarning(
                "Skipping customer {CustomerId}: {ConfigFile} is missing under {TenantDirectory}.",
                customerId,
                TenantLayout.TenantConfigFileName,
                tenantDirectory);
            return null;
        }

        TenantConfigDto? config;
        try
        {
            config = JsonSerializer.Deserialize<TenantConfigDto>(File.ReadAllText(configPath), JsonOptions);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(
                exception,
                "Skipping customer {CustomerId}: tenant config could not be read from {ConfigPath}.",
                customerId,
                configPath);
            return null;
        }

        if (config is null)
        {
            _logger.LogWarning("Skipping customer {CustomerId}: tenant config is empty.", customerId);
            return null;
        }

        var productId = InstalledServiceSettings.NullIfWhiteSpace(config.ProductId)
            ?? InstalledServiceSettings.NullIfWhiteSpace(entry.ProductId)
            ?? customerId;

        var enabled = entry.Enabled ?? true;
        var registration = new TenantRegistration(
            customerId,
            productId,
            enabled,
            tenantDirectory,
            config.Server?.Trim() ?? "",
            config.Database?.Trim() ?? "",
            config.RuntimeSqlLogin?.Trim() ?? "",
            InstalledServiceSettings.NullIfWhiteSpace(config.ClinicApiUrl));

        if (enabled && !registration.HasDatabaseConfiguration)
        {
            _logger.LogWarning(
                "Customer {CustomerId} is enabled but missing Server, Database, or RuntimeSqlLogin under {TenantDirectory}.",
                customerId,
                tenantDirectory);
        }

        return registration;
    }
}
