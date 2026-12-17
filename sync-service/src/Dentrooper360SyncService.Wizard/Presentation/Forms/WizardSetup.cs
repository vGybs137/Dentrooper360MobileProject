using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class WizardSetup
{
    public static void Show(SetupRun run)
    {
        var request = new SetupRequest();
        run.Request = request;
        ApplicationConfiguration.Initialize();
        var form = new SetupWizardForm(request, log: run.LogStandard);
        run.Form = form;
        form.HoldForDetection();
        form.InstallRequested += (_, _) => BeginInstall(run, request);
        form.RepairRequested += (_, _) => run.Plan(SetupEntry.Repair, LaunchAction.Repair);
        form.UpgradeRequested += (_, _) => BeginUpgrade(run, request);
        form.UninstallRequested += (_, _) => run.Plan(SetupEntry.Uninstall, LaunchAction.Uninstall);
        form.Shown += (_, _) => run.Engine.Detect();
        form.ShowDialog();
        if (run.ExitCode != 0)
        {
            CoreSql.RollbackGeneratedLogin(request, run.LogStandard);
        }

        request.ClearProvisioningPassword();
    }

    public static void ShowDetectedEntry(SetupRun run)
    {
        if (run.Form is null)
        {
            return;
        }

        var request = run.Request;
        var installedFolder = ServiceRegistration.InstalledFolder();
        if (!string.IsNullOrWhiteSpace(installedFolder))
        {
            request.InstallFolder = installedFolder;
        }

        var entry = SetupEntryPolicy.Decide(
            run.LaunchAction,
            run.ServicePackagePresent,
            run.RelatedMsiOperation,
            run.RelatedBundleVersion,
            run.CurrentVersion);
        run.Operation = entry;
        run.Form.DetectionComplete();
        var removeSqlLogin = run.Flag("REMOVE_SQL_LOGIN");
        var removeLogs = run.Flag("REMOVEINSTALLERLOGS");
        switch (entry)
        {
            case SetupEntry.Maintenance:
                run.Form.ShowMaintenance(MaintenanceSummary(StoredServiceConfig.Read()), removeSqlLogin, removeLogs);
                break;
            case SetupEntry.Upgrade:
                ShowUpgradeEntry(run);
                break;
            case SetupEntry.Repair:
                ShowRepairEntry(run);
                break;
            case SetupEntry.Uninstall:
                run.Form.ShowUninstall(StoredServiceConfig.Read(), removeSqlLogin, removeLogs);
                break;
            case SetupEntry.BlockedDowngrade:
                run.ReportFailure(1638, MaintenanceCompletionPolicy.DowngradeMessage);
                break;
            case SetupEntry.NotInstalled:
                run.ExitCode = 0;
                run.Finished.Set();
                run.Form.ShowFinished("Dentrooper 360 Synchronization Service is not installed.");
                break;
        }
    }

    private static void BeginInstall(SetupRun run, SetupRequest request)
    {
        run.SetInstallFolder(request.InstallFolder);
        if (request.DeploymentMode != DeploymentMode.Unspecified)
        {
            run.LogStandard(
                $"Deployment mode {request.DeploymentMode}. Core SQL server '{request.SqlServer}', database '{request.DatabaseName}', SQL authentication.");
        }

        var action = run.Form?.ApplyKind switch
        {
            WizardApply.Reconfigure => LaunchAction.Repair,
            _ => LaunchAction.Install,
        };
        var operation = run.Form?.ApplyKind switch
        {
            WizardApply.Upgrade => SetupEntry.Upgrade,
            WizardApply.Reconfigure => SetupEntry.Reconfigure,
            _ => SetupEntry.FreshInstall,
        };
        run.Plan(operation, action);
    }

    private static void BeginUpgrade(SetupRun run, SetupRequest request)
    {
        var config = StoredServiceConfig.Read();
        config.ApplyTo(request);
        var proved = CoreSql.ProveStoredRuntimeConnection(request);
        if (!proved.Succeeded)
        {
            run.LogStandard("Installation check failed: RuntimeSql.");
            run.ReportFailure(1603, proved.Message);
            return;
        }

        run.SetInstallFolder(request.InstallFolder);
        run.LogStandard("Upgrade will retest the stored runtime SQL login.");
        run.Plan(SetupEntry.Upgrade, LaunchAction.Install);
    }

    private static void ShowRepairEntry(SetupRun run)
    {
        var config = StoredServiceConfig.Read();
        var package = SqlProcedurePackage.Load(Path.Combine(AppContext.BaseDirectory, "sql"));
        if (config.IsValid
            && package.State == SqlPackageState.Ready
            && RepairProcedureGrant.PackageIsNewer(config.SchemaVersion, package.SchemaVersion))
        {
            run.LogStandard("Repair will grant the current procedures to the existing runtime login.");
            run.Form?.ShowUpgrade(
                config,
                $"{Describe(config)} Repair will grant the current procedures to the existing runtime login.",
                needsProvisioning: true);
            return;
        }

        run.Form?.ShowProgress("Repairing the service...");
        run.Plan(SetupEntry.Repair, LaunchAction.Repair);
    }

    private static void ShowUpgradeEntry(SetupRun run)
    {
        var config = StoredServiceConfig.Read();
        var package = SqlProcedurePackage.Load(Path.Combine(AppContext.BaseDirectory, "sql"));
        var path = UpgradeSqlPolicy.Decide(config.IsValid, config.SchemaVersion, package.State, package.SchemaVersion);
        switch (path)
        {
            case UpgradeSqlPath.ConfigMissing:
                run.ReportFailure(1603, "Upgrade cannot continue because the stored runtime SQL configuration is missing or corrupt. Reconfigure is required.");
                break;
            case UpgradeSqlPath.PackageInvalid:
                run.ReportFailure(1603, package.Error);
                break;
            case UpgradeSqlPath.Reprovision:
                run.LogStandard("Upgrade requires provisioning because the SQL package version increased.");
                run.Form?.ShowUpgrade(config, $"{Describe(config)} The SQL package version increased. The current runtime login is kept until the new login is verified.", needsProvisioning: true);
                break;
            default:
                run.Form?.ShowUpgrade(config, $"{Describe(config)} The stored runtime SQL login will be tested. Provisioning credentials are not required.", needsProvisioning: false);
                break;
        }
    }

    private static string MaintenanceSummary(StoredServiceConfig config) =>
        config.IsValid
            ? $"{Describe(config)} Choose repair, reconfigure, or uninstall."
            : "The service is installed. The stored runtime SQL configuration is missing or corrupt. Repair restores files. Reconfigure replaces the SQL login.";

    private static string Describe(StoredServiceConfig config) =>
        $"SQL Server: {config.Server}. Database: {config.Database}. Runtime SQL login: {config.RuntimeSqlLogin}.";
}
