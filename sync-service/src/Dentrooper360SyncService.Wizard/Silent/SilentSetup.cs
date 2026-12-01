using WixToolset.BootstrapperApplicationApi;

namespace Dentrooper360SyncService.Wizard.Silent;

internal static class SilentSetup
{
    public static void Run(SetupRun run)
    {
        run.Request = new SetupRequest();
        try
        {
            run.Engine.Detect();
            if (!run.Finished.WaitOne(0))
            {
                Execute(run);
            }

            if (!run.ApplyStarted)
            {
                run.Finished.Set();
            }

            run.Finished.WaitOne();
        }
        finally
        {
            if (run.ExitCode != 0)
            {
                CoreSql.RollbackGeneratedLogin(run.Request, run.LogStandard);
            }

            run.Request.ClearProvisioningPassword();
        }
    }

    internal static void Execute(SetupRun run)
    {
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
        if (run.Flag("RECONFIGURE") && entry is SetupEntry.Maintenance or SetupEntry.Upgrade)
        {
            entry = SetupEntry.Reconfigure;
        }

        var arguments = ReadArguments(run);
        run.SilentRemoveSqlLogin = arguments.RemoveSqlLogin;
        run.SilentRemoveLogs = run.Flag("REMOVEINSTALLERLOGS");
        var config = StoredServiceConfig.Read();
        var package = SqlProcedurePackage.Load(Path.Combine(AppContext.BaseDirectory, "sql"));
        var upgradePath = UpgradeSqlPolicy.Decide(config.IsValid, config.SchemaVersion, package.State, package.SchemaVersion);
        var runtimeConnects = false;
        if (entry == SetupEntry.Upgrade && upgradePath == UpgradeSqlPath.RetestStoredLogin && config.IsValid)
        {
            config.ApplyTo(request);
            runtimeConnects = CoreSql.ProveStoredRuntimeConnection(request).Succeeded;
        }

        if (entry == SetupEntry.Upgrade && upgradePath == UpgradeSqlPath.PackageInvalid)
        {
            run.ReportFailure(1603, package.Error);
            return;
        }

        var decision = SilentInstallPolicy.Decide(entry, arguments, upgradePath, runtimeConnects);
        if (!decision.Succeeded)
        {
            var status = entry == SetupEntry.BlockedDowngrade ? 1638 : 1603;
            run.ReportFailure(status, decision.Message);
            return;
        }

        if (decision.Step == SilentStep.None)
        {
            run.ExitCode = 0;
            run.LogStandard("Dentrooper 360 Synchronization Service is not installed.");
            return;
        }

        if (config.IsValid && decision.Step != SilentStep.FreshInstall)
        {
            config.ApplyTo(request);
        }

        if (!ApplyArguments(run, request, arguments, config, decision.PasswordFileRequired))
        {
            return;
        }

        switch (decision.Step)
        {
            case SilentStep.FreshInstall:
                if (!Provision(run, request, retainExistingLogin: false))
                {
                    return;
                }

                run.Plan(SetupEntry.FreshInstall, LaunchAction.Install);
                break;
            case SilentStep.UpgradeRetest:
                config.ApplyTo(request);
                run.LogStandard("Upgrade will retest the stored runtime SQL login.");
                run.Plan(SetupEntry.Upgrade, LaunchAction.Install);
                break;
            case SilentStep.UpgradeReprovision:
                config.ApplyTo(request);
                ApplyCommandSql(request, arguments);
                if (!GrantExisting(run, request))
                {
                    return;
                }

                run.LogStandard("Upgrade granted the current procedures to the existing runtime login.");
                run.Plan(SetupEntry.Upgrade, LaunchAction.Install);
                break;
            case SilentStep.Repair:
                if (config.IsValid
                    && package.State == SqlPackageState.Ready
                    && RepairProcedureGrant.PackageIsNewer(config.SchemaVersion, package.SchemaVersion))
                {
                    config.ApplyTo(request);
                    ApplyCommandSql(request, arguments);
                    if (string.IsNullOrWhiteSpace(arguments.PasswordFile))
                    {
                        run.ReportFailure(1603, RepairProcedureGrant.CredentialsRequiredMessage);
                        return;
                    }

                    var password = ProvisioningPasswordFile.ReadAndDelete(arguments.PasswordFile);
                    if (!password.Succeeded)
                    {
                        run.ReportFailure(1603, password.Message);
                        return;
                    }

                    request.ProvisioningPassword = password.Password;
                    request.ProvisioningUser = arguments.ProvisioningUser;
                    if (!GrantExisting(run, request))
                    {
                        return;
                    }

                    run.LogStandard("Repair granted the current procedures to the existing runtime login.");
                }

                run.Plan(SetupEntry.Repair, LaunchAction.Repair);
                break;
            case SilentStep.Reconfigure:
                if (config.IsValid)
                {
                    config.ApplyTo(request);
                }

                ApplyCommandSql(request, arguments);
                if (!Provision(run, request, retainExistingLogin: config.IsValid))
                {
                    return;
                }

                run.Plan(SetupEntry.Reconfigure, LaunchAction.Repair);
                break;
            case SilentStep.Uninstall:
                if (arguments.RemoveSqlLogin)
                {
                    if (!config.IsValid)
                    {
                        run.ReportFailure(1603, "The stored runtime SQL login could not be verified. The database was not changed.");
                        return;
                    }

                    config.ApplyTo(request);
                    request.ProvisioningUser = arguments.ProvisioningUser;
                }

                run.Plan(SetupEntry.Uninstall, LaunchAction.Uninstall);
                break;
        }
    }

    private static bool ApplyArguments(
        SetupRun run,
        SetupRequest request,
        SilentArguments arguments,
        StoredServiceConfig config,
        bool passwordFileRequired)
    {
        ApplyCommandSql(request, arguments);
        if (!string.IsNullOrWhiteSpace(arguments.InstallDirectory))
        {
            if (!SetupValidation.TryValidateInstallFolder(arguments.InstallDirectory, out var folderError))
            {
                run.ReportFailure(1603, folderError);
                return false;
            }

            request.InstallFolder = Path.GetFullPath(arguments.InstallDirectory.Trim());
        }

        if (SilentInstallPolicy.TryParseMode(arguments.DeploymentMode, out var mode))
        {
            request.DeploymentMode = mode;
        }
        else if (config.IsValid && request.DeploymentMode == DeploymentMode.Unspecified)
        {
            request.DeploymentMode = config.DeploymentMode;
        }

        if (passwordFileRequired)
        {
            var password = ProvisioningPasswordFile.ReadAndDelete(arguments.PasswordFile);
            if (!password.Succeeded)
            {
                run.ReportFailure(1603, password.Message);
                return false;
            }

            request.ProvisioningPassword = password.Password;
            request.ProvisioningUser = arguments.ProvisioningUser;
        }

        run.SetInstallFolder(request.InstallFolder);
        if (request.DeploymentMode != DeploymentMode.Unspecified)
        {
            run.LogStandard(
                $"Deployment mode {request.DeploymentMode}. Core SQL server '{request.SqlServer}', database '{request.DatabaseName}', SQL authentication.");
        }

        return true;
    }

    internal static void ApplyCommandSql(SetupRequest request, SilentArguments arguments)
    {
        if (!string.IsNullOrWhiteSpace(arguments.SqlServer))
        {
            request.SqlServer = arguments.SqlServer;
        }

        if (!string.IsNullOrWhiteSpace(arguments.SqlDatabase))
        {
            request.DatabaseName = arguments.SqlDatabase;
        }

        if (!string.IsNullOrWhiteSpace(arguments.ProvisioningUser))
        {
            request.ProvisioningUser = arguments.ProvisioningUser;
        }
    }

    private static bool Provision(SetupRun run, SetupRequest request, bool retainExistingLogin)
    {
        if (string.IsNullOrWhiteSpace(request.SqlServer))
        {
            run.ReportFailure(1603, SilentInstallPolicy.SqlArgumentsRequiredMessage);
            return false;
        }

        run.LogStandard(
            $"Deployment mode {request.DeploymentMode}. Core SQL server '{request.SqlServer}', database '{request.DatabaseName}', SQL authentication.");
        if (retainExistingLogin)
        {
            run.ConfigBackup = RuntimeConfigStore.Capture();
        }

        var provision = CoreSql.Provision(request, retainExistingLogin);
        if (!provision.Succeeded)
        {
            run.ReportFailure(1603, provision.Message);
            return false;
        }

        return true;
    }

    private static bool GrantExisting(SetupRun run, SetupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.SqlServer))
        {
            run.ReportFailure(1603, SilentInstallPolicy.SqlArgumentsRequiredMessage);
            return false;
        }

        run.ConfigBackup = RuntimeConfigStore.Capture();
        var grant = CoreSql.GrantExistingRuntimeLogin(request);
        if (!grant.Succeeded)
        {
            run.ReportFailure(1603, grant.Message);
            return false;
        }

        return true;
    }

    private static SilentArguments ReadArguments(SetupRun run) => new()
    {
        InstallDirectory = run.Variable("INSTALLDIR"),
        DeploymentMode = run.Variable("DEPLOYMENT_MODE"),
        SqlServer = run.Variable("SQL_SERVER"),
        SqlDatabase = run.Variable("SQL_DATABASE"),
        ProvisioningAuth = run.Variable("SQL_PROVISIONING_AUTH"),
        ProvisioningUser = run.Variable("SQL_PROVISIONING_USER"),
        PasswordFile = run.Variable("SQL_PROVISIONING_PASSWORD_FILE"),
        PasswordOnCommandLine = run.HasVariable("SQL_PROVISIONING_PASSWORD"),
        Reconfigure = run.Flag("RECONFIGURE"),
        RemoveSqlLogin = run.Flag("REMOVE_SQL_LOGIN"),
    };
}
