using Dentrooper360SyncService.Clinic;
using Dentrooper360SyncService.Clinic.Auth;
using Dentrooper360SyncService.Configuration;
using Dentrooper360SyncService.Licensing.Validator;
using Dentrooper360SyncService.Sync.Scheduling;
using Dentrooper360SyncService.Sync.Tenant;

namespace Dentrooper360SyncService;

public sealed class Worker(
    ILogger<Worker> logger,
    IClientLicenseValidator licenseValidator,
    ServiceDeployment deployment,
    ClinicSettings clinicSettings,
    ICoreAuthSessionService authSession,
    IHostApplicationLifetime lifetime,
    SyncScheduler scheduler) : BackgroundService
{
    public TimeSpan AuthEstablishRetryInterval { get; init; } = TimeSpan.FromMinutes(5);

    public TimeSpan ProactiveTokenRefreshInterval { get; init; } = TimeSpan.FromHours(4);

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

        if (!clinicSettings.IsConfigured)
        {
            logger.LogWarning(
                "Clinic API is not configured. Synchronization will not start until BaseUrl and ApiKey are available.");
            await WaitUntilStopped(stoppingToken);
            return;
        }

        var customerId = clinicSettings.CustomerId ?? InstalledServiceSettings.TryParseGuid(result.CustomerId);
        var productId = string.IsNullOrWhiteSpace(result.ProductId) ? null : result.ProductId.Trim();

        if (customerId is null || productId is null)
        {
            logger.LogError(
                "Clinic authentication requires a GUID customer id and product id. Synchronization will not start.");
            await WaitUntilStopped(stoppingToken);
            return;
        }

        if (!await EstablishSessionWithRetryAsync(customerId.Value, productId, stoppingToken))
        {
            return;
        }

        var tenant = TenantSyncContext.ForTenant(customerId.Value.ToString(), productId);
        var syncTask = scheduler.RunAsync(tenant, stoppingToken);
        var refreshTask = RunTokenRefreshLoopAsync(stoppingToken);

        await Task.WhenAll(syncTask, refreshTask);

        logger.LogInformation("Dentrooper360SyncService stopping.");
    }

    private async Task<bool> EstablishSessionWithRetryAsync(
        Guid customerId,
        string productId,
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            CoreAuthSessionResult established;
            try
            {
                established = await authSession.EstablishAsync(customerId, productId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return false;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Clinic authentication failed unexpectedly for customer {CustomerId}. Retrying in {RetrySeconds} seconds.",
                    customerId,
                    AuthEstablishRetryInterval.TotalSeconds);
                if (!await DelayOrCancelledAsync(AuthEstablishRetryInterval, stoppingToken))
                {
                    return false;
                }

                continue;
            }

            if (established.Succeeded)
            {
                logger.LogInformation("Clinic authentication established for customer {CustomerId}.", customerId);
                return true;
            }

            logger.LogWarning(
                "Clinic authentication is unavailable for customer {CustomerId}. Synchronization will retry in {RetrySeconds} seconds. {ErrorMessage}",
                customerId,
                AuthEstablishRetryInterval.TotalSeconds,
                established.ErrorMessage);

            if (!await DelayOrCancelledAsync(AuthEstablishRetryInterval, stoppingToken))
            {
                return false;
            }
        }

        return false;
    }

    private async Task RunTokenRefreshLoopAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (!await DelayOrCancelledAsync(ProactiveTokenRefreshInterval, stoppingToken))
            {
                return;
            }

            try
            {
                var refreshed = await authSession.ForceReauthenticateAsync(stoppingToken);
                if (refreshed.Succeeded)
                {
                    logger.LogInformation("Clinic access token refreshed on schedule.");
                }
                else
                {
                    logger.LogWarning(
                        "Scheduled clinic token refresh failed. Sync will retry authentication on demand. {ErrorMessage}",
                        refreshed.ErrorMessage);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Scheduled clinic token refresh failed unexpectedly. Sync will retry authentication on demand.");
            }
        }
    }

    private static async Task<bool> DelayOrCancelledAsync(TimeSpan delay, CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(delay, stoppingToken);
            return true;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return false;
        }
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
