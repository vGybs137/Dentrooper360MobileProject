namespace Dentrooper360SyncService;

public sealed class Worker(ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Dentrooper360SyncService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            // Sync cycle placeholder — core clinic sync logic will run here.
            logger.LogDebug("Sync service heartbeat at {Time}", DateTimeOffset.Now);
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }

        logger.LogInformation("Dentrooper360SyncService stopping.");
    }
}
