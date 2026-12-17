using Dentrooper360SyncService.Sync.Scheduling;
using Microsoft.Extensions.Logging;

namespace Dentrooper360SyncService.Worker.Configuration;

/// <summary>
/// Reloads interval / concurrency knobs from service-config.json into the running scheduler.
/// </summary>
public sealed class HostSchedulerSettingsApplier(
    SchedulerRuntimeSettings settings,
    ILogger<HostSchedulerSettingsApplier> logger)
{
    public void ReloadFromDisk(string? configDirectory = null)
    {
        var directory = string.IsNullOrWhiteSpace(configDirectory)
            ? InstalledServiceSettings.DefaultDirectory
            : configDirectory;
        var installed = InstalledServiceSettings.Read(directory);

        var interval = installed?.SyncIntervalSeconds is int seconds and > 0
            ? TimeSpan.FromSeconds(seconds)
            : MultiTenantSyncScheduler.DefaultInterval;
        var maxConcurrent = installed?.MaxConcurrentTenants is int configured and > 0
            ? configured
            : MultiTenantSyncScheduler.DefaultMaxConcurrentTenants;

        settings.Apply(interval, maxConcurrent);
        logger.LogInformation(
            "Scheduler settings applied from disk. Interval={IntervalSeconds}s MaxConcurrentTenants={MaxConcurrentTenants}.",
            interval.TotalSeconds,
            maxConcurrent);
    }
}
