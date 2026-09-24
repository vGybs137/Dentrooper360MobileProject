using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard;

internal sealed class SetupApplication : BootstrapperApplication
{
    private const string ServicePackageId = "ServicePackage";

    private SetupWizardForm? _form;
    private SetupRequest? _request;
    private int _exitCode = 1602;
    private bool _removeService;
    private bool _startupDetect = true;
    private string _failureMessage = "";
    private LaunchAction _launchAction = LaunchAction.Install;
    private LaunchAction _plannedAction = LaunchAction.Install;
    private SetupEntry _operation = SetupEntry.FreshInstall;
    private bool _servicePackagePresent;
    private RelatedOperation _relatedMsiOperation = RelatedOperation.None;
    private Version? _relatedBundleVersion;
    private Version _currentVersion = new(1, 0, 0, 0);

    public int ExitCode => _exitCode;

    protected override void OnCreate(CreateEventArgs args)
    {
        base.OnCreate(args);
        if (args.Command.Action is not LaunchAction.Unknown and not LaunchAction.Help and not LaunchAction.Layout)
        {
            _launchAction = args.Command.Action;
        }

        _currentVersion = typeof(SetupApplication).Assembly.GetName().Version ?? new Version(1, 0, 0, 0);
    }

    protected override void Run()
    {
        var uiThread = new Thread(ShowWizard)
        {
            Name = "Setup wizard",
        };
        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.Start();
        uiThread.Join();
        engine.Quit(_exitCode);
    }

    private void ShowWizard()
    {
        var request = new SetupRequest();
        _request = request;
        ApplicationConfiguration.Initialize();
        _form = new SetupWizardForm(request, log: message => engine.Log(LogLevel.Standard, message));
        _form.HoldForDetection();
        _form.InstallRequested += (_, _) => BeginInstall(request);
        _form.RepairRequested += (_, _) => PlanOperation(SetupEntry.Repair, LaunchAction.Repair);
        _form.UpgradeRequested += (_, _) => BeginUpgrade(request);
        _form.UninstallRequested += (_, _) => PlanOperation(SetupEntry.Uninstall, LaunchAction.Uninstall);
        _form.Shown += (_, _) => engine.Detect();
        _form.ShowDialog();
        if (_exitCode != 0)
        {
            CoreSql.RollbackGeneratedLogin(request);
        }

        request.ClearProvisioningPassword();
    }

    private void BeginInstall(SetupRequest request)
    {
        engine.SetVariableString("InstallFolder", request.InstallFolder, false);
        if (request.DeploymentMode != DeploymentMode.Unspecified)
        {
            engine.Log(
                LogLevel.Standard,
                $"Deployment mode {request.DeploymentMode}. Core SQL server '{request.SqlServer}', database '{request.DatabaseName}', SQL authentication.");
        }

        var action = _form?.ApplyKind switch
        {
            WizardApply.Reconfigure => LaunchAction.Repair,
            _ => LaunchAction.Install,
        };
        var operation = _form?.ApplyKind switch
        {
            WizardApply.Upgrade => SetupEntry.Upgrade,
            WizardApply.Reconfigure => SetupEntry.Reconfigure,
            _ => SetupEntry.FreshInstall,
        };
        PlanOperation(operation, action);
    }

    private void BeginUpgrade(SetupRequest request)
    {
        var config = StoredServiceConfig.Read();
        config.ApplyTo(request);
        var proved = CoreSql.ProveStoredRuntimeConnection(request);
        if (!proved.Succeeded)
        {
            engine.Log(LogLevel.Standard, "Installation check failed: RuntimeSql.");
            ReportFailure(1603, proved.Message);
            return;
        }

        engine.SetVariableString("InstallFolder", request.InstallFolder, false);
        engine.Log(LogLevel.Standard, "Upgrade will retest the stored runtime SQL login.");
        PlanOperation(SetupEntry.Upgrade, LaunchAction.Install);
    }

    private void PlanOperation(SetupEntry operation, LaunchAction action)
    {
        _operation = operation;
        _plannedAction = action;
        _startupDetect = false;
        engine.Plan(action);
    }

    protected override void OnDetectRelatedBundle(DetectRelatedBundleEventArgs args)
    {
        base.OnDetectRelatedBundle(args);
        if (args.RelationType == RelationType.Upgrade && Version.TryParse(args.Version, out var version))
        {
            if (_relatedBundleVersion is null || version > _relatedBundleVersion)
            {
                _relatedBundleVersion = version;
            }
        }
    }

    protected override void OnDetectRelatedMsiPackage(DetectRelatedMsiPackageEventArgs args)
    {
        base.OnDetectRelatedMsiPackage(args);
        if (args.Operation == RelatedOperation.Downgrade || _relatedMsiOperation == RelatedOperation.None)
        {
            _relatedMsiOperation = args.Operation;
        }
    }

    protected override void OnDetectPackageComplete(DetectPackageCompleteEventArgs args)
    {
        base.OnDetectPackageComplete(args);
        if (args.PackageId == ServicePackageId && args.State == PackageState.Present)
        {
            _servicePackagePresent = true;
        }
    }

    protected override void OnDetectComplete(DetectCompleteEventArgs args)
    {
        base.OnDetectComplete(args);
        if (_startupDetect)
        {
            _startupDetect = false;
            if (args.Status < 0)
            {
                ReportFailure(args.Status, "Detection failed.");
                return;
            }

            Post(ShowDetectedEntry);
            return;
        }

        if (args.Status < 0)
        {
            ReportFailure(args.Status, _removeService ? _failureMessage : "Detection failed.");
            return;
        }

        engine.Plan(_removeService ? LaunchAction.Uninstall : _plannedAction);
    }

    private void ShowDetectedEntry()
    {
        if (_form is null || _request is null)
        {
            return;
        }

        var installedFolder = ServiceRegistration.InstalledFolder();
        if (!string.IsNullOrWhiteSpace(installedFolder))
        {
            _request.InstallFolder = installedFolder;
        }

        var entry = SetupEntryPolicy.Decide(_launchAction, _servicePackagePresent, _relatedMsiOperation, _relatedBundleVersion, _currentVersion);
        _operation = entry;
        _form.DetectionComplete();
        var removeSqlLogin = Flag("REMOVE_SQL_LOGIN");
        var removeLogs = Flag("REMOVEINSTALLERLOGS");
        switch (entry)
        {
            case SetupEntry.Maintenance:
                _form.ShowMaintenance(MaintenanceSummary(StoredServiceConfig.Read()), removeSqlLogin, removeLogs);
                break;
            case SetupEntry.Upgrade:
                ShowUpgradeEntry();
                break;
            case SetupEntry.Repair:
                _form.ShowProgress("Repairing the service...");
                PlanOperation(SetupEntry.Repair, LaunchAction.Repair);
                break;
            case SetupEntry.Uninstall:
                _form.ShowUninstall(StoredServiceConfig.Read(), removeSqlLogin, removeLogs);
                break;
            case SetupEntry.BlockedDowngrade:
                ReportFailure(1638, MaintenanceCompletionPolicy.DowngradeMessage);
                break;
            case SetupEntry.NotInstalled:
                _exitCode = 0;
                _form.ShowFinished("Dentrooper 360 Synchronization Service is not installed.");
                break;
        }
    }

    private void ShowUpgradeEntry()
    {
        var config = StoredServiceConfig.Read();
        var package = SqlProcedurePackage.Load(Path.Combine(AppContext.BaseDirectory, "sql"));
        var path = UpgradeSqlPolicy.Decide(config.IsValid, config.SchemaVersion, package.State, package.SchemaVersion);
        switch (path)
        {
            case UpgradeSqlPath.ConfigMissing:
                ReportFailure(1603, "Upgrade cannot continue because the stored runtime SQL configuration is missing or corrupt. Reconfigure is required.");
                break;
            case UpgradeSqlPath.PackageInvalid:
                ReportFailure(1603, package.Error);
                break;
            case UpgradeSqlPath.Reprovision:
                engine.Log(LogLevel.Standard, "Upgrade requires provisioning because the SQL package version increased.");
                _form?.ShowUpgrade(config, $"{Describe(config)} The SQL package version increased. The current runtime login is kept until the new login is verified.", needsProvisioning: true);
                break;
            default:
                _form?.ShowUpgrade(config, $"{Describe(config)} The stored runtime SQL login will be tested. Provisioning credentials are not required.", needsProvisioning: false);
                break;
        }
    }

    private static string MaintenanceSummary(StoredServiceConfig config) =>
        config.IsValid
            ? $"{Describe(config)} Choose repair, reconfigure, or uninstall."
            : "The service is installed. The stored runtime SQL configuration is missing or corrupt. Repair restores files. Reconfigure replaces the SQL login.";

    private static string Describe(StoredServiceConfig config) =>
        $"SQL Server: {config.Server}. Database: {config.Database}. Runtime SQL login: {config.RuntimeSqlLogin}.";

    protected override void OnPlanComplete(PlanCompleteEventArgs args)
    {
        base.OnPlanComplete(args);
        if (args.Status < 0)
        {
            ReportFailure(args.Status, _removeService ? _failureMessage : "Planning failed.");
            return;
        }

        engine.Apply(_form?.Handle ?? IntPtr.Zero);
    }

    protected override void OnExecuteProgress(ExecuteProgressEventArgs args)
    {
        base.OnExecuteProgress(args);
        Post(() => _form?.SetProgress(args.OverallPercentage));
    }

    protected override void OnApplyComplete(ApplyCompleteEventArgs args)
    {
        base.OnApplyComplete(args);
        if (_removeService)
        {
            var message = _failureMessage;
            if (args.Status < 0)
            {
                message += " The installed files and Windows service could not be removed.";
            }

            ReportFailure(args.Status, message);
            return;
        }

        var request = _request ?? new SetupRequest();
        switch (_operation)
        {
            case SetupEntry.Upgrade:
                CompleteUpgrade(request, args.Status);
                return;
            case SetupEntry.Repair:
                CompleteRepair(request, args.Status);
                return;
            case SetupEntry.Reconfigure:
                CompleteReconfigure(request, args.Status);
                return;
            case SetupEntry.Uninstall:
                CompleteUninstall(request, args.Status);
                return;
            default:
                CompleteFreshInstall(request, args.Status);
                return;
        }
    }

    private void CompleteFreshInstall(SetupRequest request, int status)
    {
        InstallationValidationResult validation;
        if (status < 0)
        {
            validation = InstallationValidationResult.Fail(InstallationCheck.ServiceFiles, "Installation failed.");
        }
        else
        {
            Post(() => _form?.SetProgressStatus("Checking the service and the runtime SQL login..."));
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
            _exitCode = 0;
            Post(() => _form?.ShowFinished("Dentrooper 360 Synchronization Service is installed."));
            return;
        }

        _failureMessage = completion.Message;
        if (completion.DropGeneratedLogin)
        {
            var rollback = CoreSql.RollbackGeneratedLogin(request);
            if (!rollback.LoginRemoved)
            {
                _failureMessage += " The generated SQL login could not be removed.";
            }
            else if (!rollback.LocalSecretRemoved)
            {
                _failureMessage += " The local runtime secret could not be deleted.";
            }
        }

        if (status >= 0 && validation.FailedCheck is { } failedCheck)
        {
            engine.Log(LogLevel.Standard, $"Installation check failed: {failedCheck}.");
        }

        if (completion.RemoveInstalledService)
        {
            _removeService = true;
            Post(() => _form?.SetProgressStatus("Removing the service after a failed check..."));
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    engine.Detect();
                }
                catch (Exception)
                {
                    ReportFailure(1603, _failureMessage + " The installed files and Windows service could not be removed.");
                }
            });
            return;
        }

        ReportFailure(status, _failureMessage);
    }

    private void CompleteUpgrade(SetupRequest request, int status)
    {
        if (status < 0)
        {
            Finish(MaintenanceCompletionPolicy.AfterUpgrade(status, false, request.LoginCreatedThisRun), request);
            return;
        }

        Post(() => _form?.SetProgressStatus("Checking the upgraded service..."));
        var validation = InstallationValidator.Validate(request, verifyRuntimeSql: request.LoginCreatedThisRun);
        if (!validation.Succeeded)
        {
            engine.Log(LogLevel.Standard, $"Installation check failed: {validation.FailedCheck}.");
            Finish(new MaintenanceCompletion(false, false, false, false, validation.Message + " The existing runtime secret was left in place."), request);
            return;
        }

        if (!CoreSql.DropPreviousGeneratedLogin(request))
        {
            Finish(new MaintenanceCompletion(true, false, false, false, MaintenanceCompletionPolicy.UpgradeSucceededMessage + " The previous SQL login could not be removed."), request);
            return;
        }

        Finish(MaintenanceCompletionPolicy.AfterUpgrade(status, true, false), request);
    }

    private void CompleteRepair(SetupRequest request, int status)
    {
        if (status < 0)
        {
            Finish(MaintenanceCompletionPolicy.AfterRepair(status, false, false), request);
            return;
        }

        var config = StoredServiceConfig.Read();
        var sqlPath = RepairSqlPolicy.Decide(config.IsValid, config.SecretPresent);
        if (sqlPath == RepairSqlPath.ReconfigureRequired)
        {
            Finish(MaintenanceCompletionPolicy.AfterRepair(status, false, true), request);
            return;
        }

        config.ApplyTo(request);
        var proved = CoreSql.ProveStoredRuntimeConnection(request);
        if (!proved.Succeeded)
        {
            engine.Log(LogLevel.Standard, "Installation check failed: RuntimeSql.");
            Finish(MaintenanceCompletionPolicy.AfterRepair(status, false, false), request);
            return;
        }

        var validation = InstallationValidator.Validate(request, verifyRuntimeSql: false);
        if (!validation.Succeeded)
        {
            engine.Log(LogLevel.Standard, $"Installation check failed: {validation.FailedCheck}.");
            Finish(new MaintenanceCompletion(false, false, false, false, validation.Message), request);
            return;
        }

        Finish(MaintenanceCompletionPolicy.AfterRepair(status, true, false), request);
    }

    private void CompleteReconfigure(SetupRequest request, int status)
    {
        Post(() => _form?.SetProgressStatus("Checking the service and the runtime SQL login..."));
        var validation = status < 0
            ? InstallationValidationResult.Fail(InstallationCheck.ServiceRunning, "Reconfigure failed.")
            : InstallationValidator.Validate(request);
        if (status >= 0 && validation.Succeeded)
        {
            if (!CoreSql.DropPreviousGeneratedLogin(request))
            {
                Finish(new MaintenanceCompletion(true, false, false, false, MaintenanceCompletionPolicy.ReconfigureSucceededMessage + " The previous SQL login could not be removed."), request);
                return;
            }

            Finish(MaintenanceCompletionPolicy.AfterReconfigure(status, true), request);
            return;
        }

        if (validation.FailedCheck is { } failedCheck)
        {
            engine.Log(LogLevel.Standard, $"Installation check failed: {failedCheck}.");
        }

        Finish(MaintenanceCompletionPolicy.AfterReconfigure(status, false), request);
    }

    private void CompleteUninstall(SetupRequest request, int status)
    {
        var dropRequested = _form?.RemoveSqlLogin == true;
        var dropped = true;
        if (status >= 0 && dropRequested)
        {
            dropped = CoreSql.DropStoredGeneratedLogin(request);
            if (!dropped)
            {
                engine.Log(LogLevel.Standard, "The generated SQL login could not be removed. The database was not changed.");
            }
        }

        var completion = MaintenanceCompletionPolicy.AfterUninstall(status, dropRequested, dropped);
        if (status >= 0 && completion.DeleteRuntimeFiles)
        {
            RuntimeConfigStore.DeleteRuntimeFiles();
            if (_form?.RemoveInstallerLogs == true)
            {
                RuntimeConfigStore.DeleteInstallerLogs();
            }
        }

        Finish(completion, request);
    }

    private void Finish(MaintenanceCompletion completion, SetupRequest request)
    {
        if (completion.RestorePreviousConfig && _form?.ConfigBackup is { } backup)
        {
            RuntimeConfigStore.Restore(backup);
        }

        if (completion.DropLoginCreatedThisRun)
        {
            var rollback = CoreSql.RollbackGeneratedLogin(request);
            if (!rollback.LoginRemoved)
            {
                completion = completion with { Succeeded = false, Message = completion.Message + " The generated SQL login could not be removed." };
            }
        }

        if (completion.Succeeded)
        {
            _exitCode = 0;
            Post(() => _form?.ShowFinished(completion.Message));
            return;
        }

        ReportFailure(1603, completion.Message);
    }

    protected override void OnError(WixToolset.BootstrapperApplicationApi.ErrorEventArgs args)
    {
        base.OnError(args);
        if (!string.IsNullOrWhiteSpace(args.ErrorMessage))
        {
            Post(() => _form?.ShowFinished(args.ErrorMessage));
        }
    }

    private bool Flag(string name)
    {
        try
        {
            return engine.GetVariableNumeric(name) != 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void ReportFailure(int status, string message)
    {
        _exitCode = status == 0 ? 1603 : status;
        Post(() => _form?.ShowFinished($"{message} ({_exitCode})"));
    }

    private void Post(Action action)
    {
        if (_form is { IsHandleCreated: true, InvokeRequired: true })
        {
            _form.BeginInvoke(action);
            return;
        }

        action();
    }
}
