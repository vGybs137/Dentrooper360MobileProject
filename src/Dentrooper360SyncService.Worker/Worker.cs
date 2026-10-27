using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Licensing.Validator;

namespace Dentrooper360SyncService;

public sealed class Worker(
    ILogger<Worker> logger,
    IClientLicenseValidator licenseValidator,
    ServiceDeployment deployment,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Dentrooper360SyncService started in {DeploymentMode} mode.", deployment.Mode);

        if (deployment.Mode == ServiceDeploymentMode.Cloud)
        {
            logger.LogInformation("A cloud user's license is validated once when that user becomes active.");
            await WaitUntilStopped(stoppingToken);
            return;
        }

        await RunOnPremiseAsync(stoppingToken);
    }

    private async Task RunOnPremiseAsync(CancellationToken stoppingToken)
    {
        LicenseValidationResult result;
        try
        {
            result = await licenseValidator.ValidateAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "License validation failed. Stopping the on-premise service.");
            lifetime.StopApplication();
            return;
        }

        if (result.Status == LicenseValidationStatus.Invalid)
        {
            logger.LogError("License is not valid. Stopping the on-premise service.");
            lifetime.StopApplication();
            return;
        }

        if (result.Status == LicenseValidationStatus.Unavailable)
        {
            logger.LogWarning("License validation is unavailable. Synchronization will not start, and the license will not be checked again until the service restarts.");
            await WaitUntilStopped(stoppingToken);
            return;
        }

        logger.LogInformation("License validated for customer {CustomerKey}.", result.CustomerId);

        while (!stoppingToken.IsCancellationRequested)
        {
            // Sync cycle placeholder — core clinic sync logic will run here.
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        logger.LogInformation("Dentrooper360SyncService stopping.");
    }

    private static async Task WaitUntilStopped(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
