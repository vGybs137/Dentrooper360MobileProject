namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal sealed class WizardMaintenanceFlow(
    SetupRequest request,
    ModePage mode,
    DatabasePage database,
    Action<int> showPage,
    Action<Control> showOverlay,
    Action<string> setError,
    Action raiseRepair,
    Action raiseUpgrade,
    Action raiseUninstall)
{
    public string ReadyVerb { get; private set; } = "Install";

    public bool RetainExistingLogin { get; private set; }

    public bool RemoveSqlLogin { get; set; }

    public bool RemoveInstallerLogs { get; set; }

    public WizardApply ApplyKind => ReadyVerb switch
    {
        "Upgrade" => WizardApply.Upgrade,
        "Apply" => WizardApply.Reconfigure,
        _ => WizardApply.Fresh,
    };

    public void ShowMaintenance(string summary)
    {
        ReadyVerb = "Install";
        showOverlay(MaintenanceOverlay.Create(
            summary,
            BeginRepair,
            BeginReconfigure,
            () => ShowUninstall(StoredServiceConfig.Read(), RemoveSqlLogin, RemoveInstallerLogs)));
    }

    public void ShowUpgrade(StoredServiceConfig config, string summary, bool needsProvisioning)
    {
        ReadyVerb = "Upgrade";
        showOverlay(UpgradeOverlay.Create(
            summary,
            needsProvisioning,
            () => StartUpgradeProvisioning(config),
            () =>
            {
                config.ApplyTo(request);
                raiseUpgrade();
            }));
    }

    public void ShowUninstall(StoredServiceConfig config, bool removeSqlLogin, bool removeLogs)
    {
        RemoveSqlLogin = removeSqlLogin;
        RemoveInstallerLogs = removeLogs;
        showOverlay(UninstallOverlay.Create(
            config,
            removeSqlLogin,
            removeLogs,
            setError,
            value => RemoveSqlLogin = value,
            value => RemoveInstallerLogs = value,
            (user, password) =>
            {
                config.ApplyTo(request);
                request.ProvisioningUser = user;
                request.ProvisioningPassword = password;
                raiseUninstall();
            }));
    }

    public void StartReconfigure(StoredServiceConfig config)
    {
        config.ApplyTo(request);
        RetainExistingLogin = true;
        ReadyVerb = "Apply";
        if (config.DeploymentMode == DeploymentMode.Cloud)
        {
            mode.Cloud.Checked = true;
        }
        else
        {
            mode.OnPremise.Checked = true;
        }

        database.Server.Text = config.Server;
        database.Database.Text = config.Database;
        database.Status.Text = "Connection status: Not tested";
        showPage(WizardPages.Mode);
    }

    public void StartUpgradeProvisioning(StoredServiceConfig config)
    {
        config.ApplyTo(request);
        RetainExistingLogin = true;
        ReadyVerb = "Upgrade";
        database.Server.Text = config.Server;
        database.Database.Text = config.Database;
        database.Status.Text = $"Current runtime SQL login: {config.RuntimeSqlLogin}. Enter the provisioning account.";
        showPage(WizardPages.Database);
    }

    private void BeginRepair()
    {
        var config = StoredServiceConfig.Read();
        var package = SqlProcedurePackage.Load(Path.Combine(AppContext.BaseDirectory, "sql"));
        if (config.IsValid
            && package.State == SqlPackageState.Ready
            && RepairProcedureGrant.PackageIsNewer(config.SchemaVersion, package.SchemaVersion))
        {
            StartUpgradeProvisioning(config);
            database.Status.Text =
                $"Current runtime SQL login: {config.RuntimeSqlLogin}. Repair will grant the current procedures to this login. Enter the provisioning account.";
            return;
        }

        raiseRepair();
    }

    private void BeginReconfigure()
    {
        var config = StoredServiceConfig.Read();
        if (!config.IsValid)
        {
            setError("The stored service configuration is missing or corrupt.");
            return;
        }

        StartReconfigure(config);
    }
}
