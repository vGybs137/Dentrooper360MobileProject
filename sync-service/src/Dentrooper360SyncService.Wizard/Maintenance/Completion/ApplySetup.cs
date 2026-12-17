using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Maintenance.Completion;

internal static class ApplySetup
{
    public static void Complete(SetupRun run, int status)
    {
        run.LogStandard($"Apply completed with status {status} for {run.Operation}.");
        if (run.RemoveService)
        {
            var message = run.FailureMessage;
            if (status < 0)
            {
                message += " The installed files and Windows service could not be removed.";
            }

            run.ReportFailure(status, message);
            return;
        }

        var request = run.Request;
        switch (run.Operation)
        {
            case SetupEntry.Upgrade:
                CompleteUpgrade(run, request, status);
                return;
            case SetupEntry.Repair:
                CompleteRepair(run, request, status);
                return;
            case SetupEntry.Reconfigure:
                CompleteReconfigure(run, request, status);
                return;
            case SetupEntry.Uninstall:
                CompleteUninstall(run, request, status);
                return;
            default:
                CompleteFreshInstall(run, request, status);
                return;
        }
    }

    private static void CompleteFreshInstall(SetupRun run, SetupRequest request, int status)
    {
        InstallationValidationResult validation;
        if (status < 0)
        {
            validation = InstallationValidationResult.Fail(InstallationCheck.ServiceFiles, "Installation failed.");
        }
        else
        {
            run.Post(() => run.Form?.SetProgressStatus("Checking the service and the runtime SQL login..."));
            try
            {
                validation = InstallationValidator.Validate(request);
            }
            catch (Exception)
            {
                validation = InstallationValidationResult.Fail(InstallationCheck.RuntimeSql, InstallationText.RuntimeSqlUnverified);
            }
        }

        var completion = FreshInstallCompletionPolicy.AfterApply(status, validation);
        if (completion.Succeeded)
        {
            run.Succeed("Dentrooper 360 Synchronization Service is installed.");
            return;
        }

        run.FailureMessage = completion.Message;
        if (status >= 0 && validation.FailedCheck is { } failedCheck)
        {
            run.LogStandard($"Installation check failed: {failedCheck}.");
        }

        // Stop the service before DROP LOGIN so active runtime sessions do not block cleanup.
        if (completion.DropGeneratedLogin || completion.RemoveInstalledService)
        {
            run.Post(() => run.Form?.SetProgressStatus("Stopping the service before cleanup..."));
            WindowsServiceLifecycle.TryStop(run.LogStandard);
        }

        if (completion.DropGeneratedLogin)
        {
            var rollback = CoreSql.RollbackGeneratedLogin(request, run.LogStandard);
            if (!rollback.LoginRemoved)
            {
                run.FailureMessage += " The generated SQL login could not be removed.";
            }
            else if (!rollback.LocalSecretRemoved)
            {
                run.FailureMessage += " The local runtime secret could not be deleted.";
            }
        }

        if (completion.RemoveInstalledService)
        {
            run.RemoveService = true;
            run.Post(() => run.Form?.SetProgressStatus("Removing the service after a failed check..."));
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    run.Engine.Detect();
                }
                catch (Exception)
                {
                    run.ReportFailure(1603, run.FailureMessage + " The installed files and Windows service could not be removed.");
                }
            });
            return;
        }

        run.ReportFailure(status, run.FailureMessage);
    }

    private static void CompleteUpgrade(SetupRun run, SetupRequest request, int status)
    {
        if (status < 0)
        {
            Finish(run, MaintenanceCompletionPolicy.AfterUpgrade(status, false, request.LoginCreatedThisRun), request);
            return;
        }

        run.Post(() => run.Form?.SetProgressStatus("Checking the upgraded service..."));
        var validation = InstallationValidator.Validate(request, verifyRuntimeSql: request.LoginCreatedThisRun);
        if (!validation.Succeeded)
        {
            run.LogStandard($"Installation check failed: {validation.FailedCheck}.");
            Finish(run, new MaintenanceCompletion(false, false, false, false, validation.Message + " The existing runtime secret was left in place."), request);
            return;
        }

        if (!CoreSql.DropPreviousGeneratedLogin(request, run.LogStandard))
        {
            Finish(run, new MaintenanceCompletion(true, false, false, false, MaintenanceCompletionPolicy.UpgradeSucceededMessage + " The previous SQL login could not be removed."), request);
            return;
        }

        Finish(run, MaintenanceCompletionPolicy.AfterUpgrade(status, true, false), request);
    }

    private static void CompleteRepair(SetupRun run, SetupRequest request, int status)
    {
        if (status < 0)
        {
            Finish(run, MaintenanceCompletionPolicy.AfterRepair(status, false, false), request);
            return;
        }

        var config = StoredServiceConfig.Read();
        var sqlPath = RepairSqlPolicy.Decide(config.IsValid, config.SecretPresent);
        if (sqlPath == RepairSqlPath.ReconfigureRequired)
        {
            Finish(run, MaintenanceCompletionPolicy.AfterRepair(status, false, true), request);
            return;
        }

        config.ApplyTo(request);
        var proved = CoreSql.ProveStoredRuntimeConnection(request);
        if (!proved.Succeeded)
        {
            run.LogStandard("Installation check failed: RuntimeSql.");
            Finish(run, MaintenanceCompletionPolicy.AfterRepair(status, false, false), request);
            return;
        }

        var validation = InstallationValidator.Validate(request, verifyRuntimeSql: false);
        if (!validation.Succeeded)
        {
            run.LogStandard($"Installation check failed: {validation.FailedCheck}.");
            Finish(run, new MaintenanceCompletion(false, false, false, false, validation.Message), request);
            return;
        }

        Finish(run, MaintenanceCompletionPolicy.AfterRepair(status, true, false), request);
    }

    private static void CompleteReconfigure(SetupRun run, SetupRequest request, int status)
    {
        run.Post(() => run.Form?.SetProgressStatus("Checking the service and the runtime SQL login..."));
        var validation = status < 0
            ? InstallationValidationResult.Fail(InstallationCheck.ServiceRunning, "Reconfigure failed.")
            : InstallationValidator.Validate(request);
        if (status >= 0 && validation.Succeeded)
        {
            if (!CoreSql.DropPreviousGeneratedLogin(request, run.LogStandard))
            {
                Finish(run, new MaintenanceCompletion(true, false, false, false, MaintenanceCompletionPolicy.ReconfigureSucceededMessage + " The previous SQL login could not be removed."), request);
                return;
            }

            Finish(run, MaintenanceCompletionPolicy.AfterReconfigure(status, true), request);
            return;
        }

        if (validation.FailedCheck is { } failedCheck)
        {
            run.LogStandard($"Installation check failed: {failedCheck}.");
        }

        Finish(run, MaintenanceCompletionPolicy.AfterReconfigure(status, false), request);
    }

    private static void CompleteUninstall(SetupRun run, SetupRequest request, int status)
    {
        var dropRequested = run.Form?.RemoveSqlLogin == true || run.SilentRemoveSqlLogin;
        var dropped = true;
        if (status >= 0 && dropRequested)
        {
            dropped = CoreSql.DropStoredGeneratedLogin(request, run.LogStandard);
            if (!dropped)
            {
                run.LogStandard("The generated SQL login could not be removed. The database was not changed.");
            }
        }

        var completion = MaintenanceCompletionPolicy.AfterUninstall(status, dropRequested, dropped);
        if (status >= 0 && completion.DeleteRuntimeFiles)
        {
            RuntimeConfigStore.DeleteRuntimeFiles();
            if (run.Form?.RemoveInstallerLogs == true || run.SilentRemoveLogs)
            {
                RuntimeConfigStore.DeleteInstallerLogs();
            }
        }

        Finish(run, completion, request);
    }

    private static void Finish(SetupRun run, MaintenanceCompletion completion, SetupRequest request)
    {
        var backup = run.Form?.ConfigBackup ?? run.ConfigBackup;
        if (completion.RestorePreviousConfig && backup is { } captured)
        {
            RuntimeConfigStore.Restore(captured);
        }

        if (completion.DropLoginCreatedThisRun)
        {
            run.Post(() => run.Form?.SetProgressStatus("Stopping the service before SQL login cleanup..."));
            var wasStopped = WindowsServiceLifecycle.TryStop(run.LogStandard);
            var rollback = CoreSql.RollbackGeneratedLogin(request, run.LogStandard);
            if (!rollback.LoginRemoved)
            {
                completion = completion with { Succeeded = false, Message = completion.Message + " The generated SQL login could not be removed." };
            }

            // Keep the installed service available after restoring the previous runtime login.
            if (wasStopped && completion.RestorePreviousConfig)
            {
                WindowsServiceLifecycle.TryStart(run.LogStandard);
            }
        }

        if (completion.Succeeded)
        {
            run.Succeed(completion.Message);
            return;
        }

        run.ReportFailure(1603, completion.Message);
    }
}
