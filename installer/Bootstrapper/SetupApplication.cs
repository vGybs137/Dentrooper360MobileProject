using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard;

internal sealed class SetupApplication : BootstrapperApplication
{
    private SetupWizardForm? _form;
    private SetupRequest? _request;
    private int _exitCode = 1602;
    private bool _removeService;
    private string _failureMessage = "";

    public int ExitCode => _exitCode;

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
        _form.InstallRequested += (_, _) => BeginInstall(request);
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
        engine.Log(
            LogLevel.Standard,
            $"Deployment mode {request.DeploymentMode}. Core SQL server '{request.SqlServer}', database '{request.DatabaseName}', SQL authentication.");
        engine.Detect();
    }

    protected override void OnDetectComplete(DetectCompleteEventArgs args)
    {
        base.OnDetectComplete(args);
        if (args.Status < 0)
        {
            ReportFailure(args.Status, _removeService ? _failureMessage : "Detection failed.");
            return;
        }

        engine.Plan(_removeService ? LaunchAction.Uninstall : LaunchAction.Install);
    }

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
        InstallationValidationResult validation;
        if (args.Status < 0)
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

        var completion = FreshInstallCompletionPolicy.AfterApply(args.Status, validation);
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

        if (args.Status >= 0 && validation.FailedCheck is { } failedCheck)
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

        ReportFailure(args.Status, _failureMessage);
    }

    protected override void OnError(WixToolset.BootstrapperApplicationApi.ErrorEventArgs args)
    {
        base.OnError(args);
        if (!string.IsNullOrWhiteSpace(args.ErrorMessage))
        {
            Post(() => _form?.ShowFinished(args.ErrorMessage));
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
