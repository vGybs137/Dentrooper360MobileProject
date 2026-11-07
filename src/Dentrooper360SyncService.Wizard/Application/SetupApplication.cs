using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Application;

internal sealed class SetupApplication : BootstrapperApplication
{
    private SetupRun? _run;

    public int ExitCode => _run?.ExitCode ?? 1602;

    private SetupRun Session => _run ?? throw new InvalidOperationException("Setup has not been created.");

    protected override void OnCreate(CreateEventArgs args)
    {
        base.OnCreate(args);
        var run = new SetupRun(engine);
        if (args.Command.Action is not LaunchAction.Unknown and not LaunchAction.Help and not LaunchAction.Layout)
        {
            run.LaunchAction = args.Command.Action;
        }

        run.CurrentVersion = typeof(SetupApplication).Assembly.GetName().Version ?? new Version(1, 0, 0, 0);
        run.Quiet = args.Command.Display is Display.None or Display.Passive or Display.Embedded;
        _run = run;
    }

    protected override void Run()
    {
        var run = Session;
        InstallerFileLog.Start(run.Quiet ? "Silent setup" : "Wizard setup");
        run.LogStandard($"Dentrooper 360 Synchronization Service setup {run.CurrentVersion} starting.");
        if (run.Quiet)
        {
            SilentSetup.Run(run);
            engine.Quit(run.ExitCode);
            return;
        }

        var uiThread = new Thread(() => WizardSetup.Show(run))
        {
            Name = "Setup wizard",
        };
        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.Start();
        uiThread.Join();
        engine.Quit(run.ExitCode);
    }

    protected override void OnDetectRelatedBundle(DetectRelatedBundleEventArgs args)
    {
        base.OnDetectRelatedBundle(args);
        var run = Session;
        if (args.RelationType == RelationType.Upgrade && Version.TryParse(args.Version, out var version))
        {
            if (run.RelatedBundleVersion is null || version > run.RelatedBundleVersion)
            {
                run.RelatedBundleVersion = version;
            }
        }
    }

    protected override void OnDetectRelatedMsiPackage(DetectRelatedMsiPackageEventArgs args)
    {
        base.OnDetectRelatedMsiPackage(args);
        if (args.Operation == RelatedOperation.Downgrade || Session.RelatedMsiOperation == RelatedOperation.None)
        {
            Session.RelatedMsiOperation = args.Operation;
        }
    }

    protected override void OnDetectPackageComplete(DetectPackageCompleteEventArgs args)
    {
        base.OnDetectPackageComplete(args);
        if (args.PackageId == SetupRun.ServicePackageId && args.State == PackageState.Present)
        {
            Session.ServicePackagePresent = true;
        }
    }

    protected override void OnDetectComplete(DetectCompleteEventArgs args)
    {
        base.OnDetectComplete(args);
        var run = Session;
        if (run.StartupDetect)
        {
            run.StartupDetect = false;
            if (args.Status < 0)
            {
                run.ReportFailure(args.Status, "Detection failed.");
                return;
            }

            if (!run.Quiet)
            {
                run.Post(() => WizardSetup.ShowDetectedEntry(run));
            }

            return;
        }

        if (args.Status < 0)
        {
            run.ReportFailure(args.Status, run.RemoveService ? run.FailureMessage : "Detection failed.");
            return;
        }

        engine.Plan(run.RemoveService ? LaunchAction.Uninstall : run.PlannedAction);
    }

    protected override void OnPlanComplete(PlanCompleteEventArgs args)
    {
        base.OnPlanComplete(args);
        var run = Session;
        if (args.Status < 0)
        {
            run.ReportFailure(args.Status, run.RemoveService ? run.FailureMessage : "Planning failed.");
            return;
        }

        engine.Apply(run.Form?.Handle ?? IntPtr.Zero);
    }

    protected override void OnExecuteProgress(ExecuteProgressEventArgs args)
    {
        base.OnExecuteProgress(args);
        Session.Post(() => Session.Form?.SetProgress(args.OverallPercentage));
    }

    protected override void OnApplyComplete(ApplyCompleteEventArgs args)
    {
        base.OnApplyComplete(args);
        ApplySetup.Complete(Session, args.Status);
    }

    protected override void OnError(WixToolset.BootstrapperApplicationApi.ErrorEventArgs args)
    {
        base.OnError(args);
        if (!string.IsNullOrWhiteSpace(args.ErrorMessage))
        {
            Session.LogStandard($"Burn error: {args.ErrorMessage}");
            Session.Post(() => Session.Form?.ShowFinished(args.ErrorMessage));
        }
    }
}
