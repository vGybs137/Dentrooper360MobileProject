using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Management.Diagnostics;
using Dentrooper360SyncService.Management.Ipc;
using Dentrooper360SyncService.Management.Logging;
using Dentrooper360SyncService.Management.ServiceControl;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Manager.Workspace;

internal enum ServiceControlCommand
{
    Start,
    Stop,
    Restart,
}

internal sealed record ServiceSnapshot(SyncServiceStatus Status);

internal sealed record HostSnapshot(HostServiceConfig? Host);

internal sealed record TenantListSnapshot(IReadOnlyList<ManagedTenant> Tenants);

internal sealed record ActivitySnapshot(SyncStatusSnapshot Status);

internal sealed record LogFilesSnapshot(IReadOnlyList<ServiceLogFile> Files, string DirectoryPath);

internal sealed record LogTextSnapshot(string Text);

internal sealed record DiagnosticSnapshot(string Report);

internal sealed record HostSaveResult(IReadOnlyList<string> Notes);

internal sealed class ManagerWorkspace
{
    private readonly string _rootDirectory;
    private readonly HostServiceConfigStore _hostStore;
    private readonly TenantRegistryStore _tenantStore;
    private readonly SyncWindowsService _windowsService;
    private readonly InstallationDiagnostics _diagnostics;
    private readonly ManagementIpcClient _ipc;
    private readonly SemaphoreSlim _storeGate = new(1, 1);

    public ManagerWorkspace(
        string rootDirectory,
        HostServiceConfigStore hostStore,
        TenantRegistryStore tenantStore,
        SyncWindowsService windowsService,
        InstallationDiagnostics diagnostics,
        ManagementIpcClient ipc)
    {
        _rootDirectory = string.IsNullOrWhiteSpace(rootDirectory)
            ? SyncServicePaths.DefaultRootDirectory
            : rootDirectory;
        _hostStore = hostStore;
        _tenantStore = tenantStore;
        _windowsService = windowsService;
        _diagnostics = diagnostics;
        _ipc = ipc;
    }

    public string RootDirectory => _rootDirectory;

    public Task<ServiceSnapshot> GetServiceStatusAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => new ServiceSnapshot(_windowsService.GetStatus()), cancellationToken);

    public Task<ServiceSnapshot> ControlServiceAsync(
        ServiceControlCommand command,
        TimeSpan timeout,
        CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            var status = command switch
            {
                ServiceControlCommand.Start => _windowsService.Start(timeout),
                ServiceControlCommand.Stop => _windowsService.Stop(timeout),
                ServiceControlCommand.Restart => _windowsService.Restart(timeout),
                _ => throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown service command."),
            };
            return new ServiceSnapshot(status);
        }, cancellationToken);

    public Task<HostSnapshot> LoadHostAsync(CancellationToken cancellationToken = default) =>
        RunStoreAsync(() => new HostSnapshot(_hostStore.TryRead()), cancellationToken);

    public async Task<HostSaveResult> SaveHostAsync(
        HostServiceConfig config,
        string? runtimeSqlPassword,
        string? clinicApiKey,
        bool invalidateCaches,
        CancellationToken cancellationToken = default)
    {
        HostServiceConfig? existingHost = null;
        try
        {
            existingHost = await RunStoreAsync(() => _hostStore.TryRead(), cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            existingHost = null;
        }
        var hostClinicChanged = existingHost is null
            || !string.IsNullOrWhiteSpace(clinicApiKey)
            || !string.Equals(existingHost.ClinicApiUrl ?? "", config.ClinicApiUrl ?? "", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(existingHost.ClinicCustomerId ?? "", config.ClinicCustomerId ?? "", StringComparison.OrdinalIgnoreCase);
        if (hostClinicChanged)
        {
            await CoreSessionRevoker.TryRevokeAsync(
                _rootDirectory,
                existingHost?.ClinicApiUrl ?? config.ClinicApiUrl,
                cancellationToken).ConfigureAwait(false);
        }

        await RunStoreAsync(
            () => _hostStore.Save(config, runtimeSqlPassword, clinicApiKey),
            cancellationToken).ConfigureAwait(false);

        var notes = new List<string> { "Host settings saved." };
        try
        {
            var applied = await _ipc.ReloadHostSettingsAsync(cancellationToken).ConfigureAwait(false);
            notes.Add(
                $"Applied live: interval={applied.SyncIntervalSeconds}s, maxConcurrent={applied.MaxConcurrentTenants}.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            notes.Add("Live reload skipped: " + ex.Message);
        }

        if (invalidateCaches)
        {
            try
            {
                notes.Add(await _ipc.InvalidateCachesAsync(cancellationToken: cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                notes.Add("Cache invalidation skipped: " + ex.Message);
            }
        }

        return new HostSaveResult(notes);
    }

    public Task<TenantListSnapshot> LoadTenantsAsync(CancellationToken cancellationToken = default) =>
        RunStoreAsync(() => new TenantListSnapshot(_tenantStore.List()), cancellationToken);

    public async Task<ManagedTenant> UpsertTenantAsync(
        TenantUpsertRequest request,
        CancellationToken cancellationToken = default)
    {
        var existing = (await LoadTenantsAsync(cancellationToken).ConfigureAwait(false))
            .Tenants.FirstOrDefault(tenant =>
                !tenant.IsInstallationDefault
                && string.Equals(tenant.Index.CustomerId, request.CustomerId.Trim(), StringComparison.OrdinalIgnoreCase));
        var clinicChanged = existing is null
            || !string.IsNullOrWhiteSpace(request.ClinicApiKey)
            || ClinicRefreshStateStore.HasBlockedOrUnreadableCredential(existing.TenantDirectory)
            || !string.Equals(existing.Config.ClinicApiUrl ?? "", request.ClinicApiUrl?.Trim() ?? "", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(
                existing.Index.ProductId ?? existing.Config.ProductId ?? "",
                request.ProductId?.Trim() ?? "",
                StringComparison.Ordinal)
            || !string.Equals(
                existing.Config.ClinicCustomerId ?? "",
                request.ClinicCustomerId?.Trim() ?? "",
                StringComparison.OrdinalIgnoreCase);
        if (existing is not null && clinicChanged)
        {
            await CoreSessionRevoker.TryRevokeAsync(
                existing.TenantDirectory,
                existing.Config.ClinicApiUrl,
                cancellationToken).ConfigureAwait(false);
        }

        return await RunStoreAsync(() => _tenantStore.Upsert(request), cancellationToken).ConfigureAwait(false);
    }

    public Task SetTenantEnabledAsync(string customerId, bool enabled, CancellationToken cancellationToken = default) =>
        RunStoreAsync(() => _tenantStore.SetEnabled(customerId, enabled), cancellationToken);

    public async Task RemoveTenantAsync(string customerId, CancellationToken cancellationToken = default)
    {
        var existing = (await LoadTenantsAsync(cancellationToken).ConfigureAwait(false))
            .Tenants.FirstOrDefault(tenant =>
                string.Equals(tenant.Index.CustomerId, customerId, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            await CoreSessionRevoker.TryRevokeAsync(
                existing.TenantDirectory,
                existing.Config.ClinicApiUrl,
                cancellationToken).ConfigureAwait(false);
        }

        try
        {
            await _ipc.InvalidateCachesAsync(customerId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
        }

        await RunStoreAsync(() => _tenantStore.Remove(customerId, deleteFiles: true), cancellationToken).ConfigureAwait(false);
    }

    public Task<string> InvalidateCachesAsync(string? customerId = null, CancellationToken cancellationToken = default) =>
        _ipc.InvalidateCachesAsync(customerId, cancellationToken);

    public async Task<ActivitySnapshot> LoadActivityAsync(CancellationToken cancellationToken = default)
    {
        var status = await _ipc.GetStatusAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        return new ActivitySnapshot(status);
    }

    public Task<string> TriggerSyncAsync(string customerId, CancellationToken cancellationToken = default) =>
        _ipc.TriggerSyncAsync(customerId, cancellationToken);

    public Task<LogFilesSnapshot> ListLogsAsync(CancellationToken cancellationToken = default) =>
        Task.Run(
            () => new LogFilesSnapshot(
                ServiceLogCatalog.List(_rootDirectory),
                ServiceLogCatalog.DirectoryPath(_rootDirectory)),
            cancellationToken);

    public Task<LogTextSnapshot> ReadLogTailAsync(string path, CancellationToken cancellationToken = default) =>
        Task.Run(
            () => new LogTextSnapshot(ServiceLogCatalog.ReadTail(
                path,
                maxBytes: ServiceLogCatalog.DisplayMaxBytes,
                maxLines: ServiceLogCatalog.DisplayMaxLines)),
            cancellationToken);

    public string EnsureLogDirectory()
    {
        var directory = ServiceLogCatalog.DirectoryPath(_rootDirectory);
        Directory.CreateDirectory(directory);
        return directory;
    }

    public Task<DiagnosticSnapshot> LoadDiagnosticsAsync(CancellationToken cancellationToken = default) =>
        RunStoreAsync(() => new DiagnosticSnapshot(_diagnostics.Inspect().Format()), cancellationToken);

    public static bool RequiresCacheInvalidation(ManagedTenant? existing, TenantUpsertRequest request)
    {
        if (existing is null
            || !string.IsNullOrWhiteSpace(request.RuntimeSqlPassword)
            || !string.IsNullOrWhiteSpace(request.ClinicApiKey)
            || ClinicRefreshStateStore.HasBlockedOrUnreadableCredential(existing.TenantDirectory))
        {
            return true;
        }

        var config = existing.Config;
        var existingProductId = existing.Index.ProductId ?? config.ProductId ?? "";
        return !string.Equals(config.Server, request.Server.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(config.Database, request.Database.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(config.RuntimeSqlLogin, request.RuntimeSqlLogin.Trim(), StringComparison.Ordinal)
            || !string.Equals(config.ClinicApiUrl ?? "", request.ClinicApiUrl?.Trim() ?? "", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(existingProductId, request.ProductId?.Trim() ?? "", StringComparison.Ordinal)
            || !string.Equals(config.ClinicCustomerId ?? "", request.ClinicCustomerId?.Trim() ?? "", StringComparison.OrdinalIgnoreCase);
    }

    private Task<T> RunStoreAsync<T>(Func<T> action, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            _storeGate.Wait(cancellationToken);
            try
            {
                return action();
            }
            finally
            {
                _storeGate.Release();
            }
        }, cancellationToken);

    private Task RunStoreAsync(Action action, CancellationToken cancellationToken) =>
        RunStoreAsync(
            () =>
            {
                action();
                return true;
            },
            cancellationToken);
}
