using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Application.Session;

internal sealed class SetupRun(IEngine engine)
{
    public const string ServicePackageId = "ServicePackage";

    public IEngine Engine { get; } = engine;

    public SetupWizardForm? Form { get; set; }

    public SetupRequest Request { get; set; } = new();

    public int ExitCode { get; set; } = 1602;

    public bool RemoveService { get; set; }

    public bool StartupDetect { get; set; } = true;

    public string FailureMessage { get; set; } = "";

    public LaunchAction LaunchAction { get; set; } = LaunchAction.Install;

    public LaunchAction PlannedAction { get; set; } = LaunchAction.Install;

    public SetupEntry Operation { get; set; } = SetupEntry.FreshInstall;

    public bool ServicePackagePresent { get; set; }

    public RelatedOperation RelatedMsiOperation { get; set; } = RelatedOperation.None;

    public Version? RelatedBundleVersion { get; set; }

    public Version CurrentVersion { get; set; } = new(1, 0, 0, 0);

    public bool Quiet { get; set; }

    public bool ApplyStarted { get; set; }

    public bool SilentRemoveSqlLogin { get; set; }

    public bool SilentRemoveLogs { get; set; }

    public RuntimeConfigBackup? ConfigBackup { get; set; }

    public ManualResetEvent Finished { get; } = new(false);

    public void Plan(SetupEntry operation, LaunchAction action)
    {
        Operation = operation;
        PlannedAction = action;
        StartupDetect = false;
        ApplyStarted = true;
        Engine.Plan(action);
    }

    public void ReportFailure(int status, string message)
    {
        ExitCode = status == 0 ? 1603 : status;
        LogStandard($"Setup failed ({ExitCode}): {message}");
        Post(() => Form?.ShowFinished($"{message} ({ExitCode})"));
        Finished.Set();
    }

    public void Succeed(string message)
    {
        ExitCode = 0;
        LogStandard($"Setup succeeded: {message}");
        Finished.Set();
        Post(() => Form?.ShowFinished(message));
    }

    public void Post(Action action)
    {
        if (Form is { IsHandleCreated: true, InvokeRequired: true })
        {
            Form.BeginInvoke(action);
            return;
        }

        action();
    }

    public string Variable(string name)
    {
        try
        {
            return Engine.GetVariableString(name) ?? "";
        }
        catch (Exception exception)
        {
            Engine.Log(LogLevel.Verbose, $"Burn variable {name} was not read. {exception.Message}");
            return "";
        }
    }

    public bool HasVariable(string name)
    {
        try
        {
            var value = Engine.GetVariableString(name);
            return !string.IsNullOrEmpty(value);
        }
        catch (Exception exception)
        {
            Engine.Log(LogLevel.Verbose, $"Burn variable {name} was not read. {exception.Message}");
            return false;
        }
    }

    public bool Flag(string name)
    {
        try
        {
            return Engine.GetVariableNumeric(name) != 0;
        }
        catch (Exception exception)
        {
            Engine.Log(LogLevel.Verbose, $"Burn variable {name} was not read. {exception.Message}");
            return false;
        }
    }

    public void SetInstallFolder(string folder) => Engine.SetVariableString("InstallFolder", folder, false);

    public void LogStandard(string message)
    {
        Engine.Log(LogLevel.Standard, message);
        InstallerFileLog.Write(message);
    }
}
