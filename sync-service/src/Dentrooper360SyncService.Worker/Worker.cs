using Dentrooper360SyncService.Worker.Configuration;
using Dentrooper360SyncService.Sync.Scheduling;

namespace Dentrooper360SyncService.Worker;

public sealed class Worker(
    ILogger<Worker> logger,
    ServiceDeployment deployment,
    MultiTenantSyncScheduler scheduler) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Dentrooper360SyncService started in {DeploymentMode} mode.",
            deployment.Mode);

        try
        {
            await scheduler.RunAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }

        logger.LogInformation("Dentrooper360SyncService stopping.");
    }
}
