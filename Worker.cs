using Dentrooper360SyncService.Data;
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

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await licenseValidator.ValidateAsync(stoppingToken);
                if (result.Status == LicenseValidationStatus.Valid)
                {
                    logger.LogInformation("License validated for customer {CustomerKey}.", result.CustomerKey);
                    // Sync cycle placeholder — core clinic sync logic will run here.
                }
                else if (result.Status == LicenseValidationStatus.Unavailable)
                {
                    logger.LogWarning("License validation is unavailable. Synchronization skipped until the next cycle.");
                }
                else if (StopForInvalidLicense(result.CustomerKey))
                {
                    return;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "License validation failed.");
                if (StopForInvalidLicense(null))
                {
                    return;
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }

        logger.LogInformation("Dentrooper360SyncService stopping.");
    }

    private bool StopForInvalidLicense(string? customerKey)
    {
        if (deployment.Mode == ServiceDeploymentMode.Cloud)
        {
            logger.LogWarning(
                "License is not valid for customer {CustomerKey}. Synchronization for this user has stopped. The service remains running.",
                customerKey ?? "unknown");
            return true;
        }

        logger.LogError("License is not valid. Stopping the on-premise service.");
        lifetime.StopApplication();
        return true;
    }
}
