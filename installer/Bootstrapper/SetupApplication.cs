using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard;

internal sealed class SetupApplication : BootstrapperApplication
{
    private SetupWizardForm? _form;
    private int _exitCode = 1602;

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
        ApplicationConfiguration.Initialize();
        _form = new SetupWizardForm(request, log: message => engine.Log(LogLevel.Standard, message));
        _form.InstallRequested += (_, _) => BeginInstall(request);
        _form.ShowDialog();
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
            ReportFailure(args.Status, "Detection failed.");
            return;
        }

        engine.Plan(LaunchAction.Install);
    }

    protected override void OnPlanComplete(PlanCompleteEventArgs args)
    {
        base.OnPlanComplete(args);
        if (args.Status < 0)
        {
            ReportFailure(args.Status, "Planning failed.");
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
        if (args.Status < 0)
        {
            ReportFailure(args.Status, "Installation failed.");
            return;
        }

        _exitCode = 0;
        Post(() => _form?.ShowFinished("Dentrooper 360 Synchronization Service is installed."));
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
