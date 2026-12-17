namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal sealed class SetupWizardForm : Form
{
    private readonly SetupRequest _request;
    private readonly Panel[] _pages;
    private readonly Label _error = new() { AutoSize = false, ForeColor = Color.DarkRed, Height = 64 };
    private readonly Button _back = new() { Text = "Back", Width = 90 };
    private readonly Button _next = new() { Text = "Next", Width = 90 };
    private readonly Button _cancel = new() { Text = "Cancel", Width = 90 };
    private readonly PrerequisitesPage _prerequisites = new();
    private readonly LocationPage _location;
    private readonly ModePage _mode = new();
    private readonly DatabasePage _database = new();
    private readonly ProvisionPage _provision = new();
    private readonly ReadyPage _ready = new();
    private readonly ProgressPage _progress = new();
    private readonly FinishedPage _finished = new();
    private readonly CoreDatabaseConfigurationSession _session;
    private readonly Panel _overlayHost = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly WizardDatabaseFlow _databaseFlow;
    private readonly WizardMaintenanceFlow _maintenance;
    private int _page;
    private bool _installing;
    private bool _busy;
    private bool _sqlReady;
    private bool _detectionComplete = true;
    private bool _overlay;

    public event EventHandler? InstallRequested;
    public event EventHandler? RepairRequested;
    public event EventHandler? UpgradeRequested;
    public event EventHandler? UninstallRequested;

    public RuntimeConfigBackup? ConfigBackup { get; private set; }

    public bool RemoveSqlLogin
    {
        get => _maintenance.RemoveSqlLogin;
        private set => _maintenance.RemoveSqlLogin = value;
    }

    public bool RemoveInstallerLogs
    {
        get => _maintenance.RemoveInstallerLogs;
        private set => _maintenance.RemoveInstallerLogs = value;
    }

    public SetupWizardForm(SetupRequest request, ICoreDatabaseConnectionTester? connectionTester = null, Action<string>? log = null, ICoreSqlBrowser? browser = null)
    {
        _request = request;
        _session = new CoreDatabaseConfigurationSession(connectionTester ?? new OdbcCoreDatabaseConnectionTester(new SqlServerOdbcProbe()), log);
        _location = new LocationPage(request.InstallFolder);
        _pages =
        [
            new WelcomePage().Control,
            _prerequisites.Control,
            _location.Control,
            _mode.Control,
            _database.Control,
            _provision.Control,
            _ready.Control,
            _progress.Control,
            _finished.Control,
        ];
        WizardFrame.Attach(this, _pages, _overlayHost, _error, _back, _next, _cancel);
        _databaseFlow = new WizardDatabaseFlow(request, _database, _session, browser ?? new OdbcCoreSqlBrowser(), log, this, message => _error.Text = message, RefreshNavigation);
        _maintenance = new WizardMaintenanceFlow(
            request,
            _mode,
            _database,
            ShowPage,
            ShowOverlay,
            message => _error.Text = message,
            () => BeginRequested(RepairRequested),
            () => BeginRequested(UpgradeRequested),
            () => BeginRequested(UninstallRequested));

        _back.Click += (_, _) => ShowPage(_page - 1);
        _next.Click += (_, _) => _ = AdvanceAsync();
        _cancel.Click += (_, _) => Close();
        FormClosing += (_, e) => e.Cancel = _installing;
        _database.TestConnection.Click += (_, _) => _ = _databaseFlow.TestAsync();
        _database.BrowseServers.Click += (_, _) => _ = _databaseFlow.BrowseServersAsync();
        _database.BrowseDatabases.Click += (_, _) => _ = _databaseFlow.BrowseDatabasesAsync();
        _database.Server.TextChanged += (_, _) => _databaseFlow.OnFieldsChanged();
        _database.Database.TextChanged += (_, _) => _databaseFlow.OnFieldsChanged();
        _database.Username.TextChanged += (_, _) => _databaseFlow.OnFieldsChanged();
        _database.Password.TextChanged += (_, _) => _databaseFlow.OnFieldsChanged();
        ShowPage(0);
    }

    public void SetProgress(int percent)
    {
        _progress.Bar.Value = Math.Clamp(percent, 0, 100);
        _progress.Status.Text = $"Installing... {_progress.Bar.Value}%";
    }

    public void SetProgressStatus(string message) => _progress.Status.Text = message;

    public void ShowFinished(string message)
    {
        _installing = false;
        _finished.Result.Text = message;
        _database.Password.Clear();
        ShowPage(_pages.Length - 1);
    }

    internal void ShowProgress(string message)
    {
        _installing = true;
        SetProgressStatus(message);
        ShowPage(WizardPages.Install);
    }

    internal WizardApply ApplyKind => _maintenance.ApplyKind;

    internal void HoldForDetection()
    {
        _detectionComplete = false;
        RefreshNavigation();
    }

    internal void DetectionComplete()
    {
        _detectionComplete = true;
        RefreshNavigation();
    }

    internal void ShowMaintenance(string summary, bool removeSqlLogin = false, bool removeInstallerLogs = false)
    {
        RemoveSqlLogin = removeSqlLogin;
        RemoveInstallerLogs = removeInstallerLogs;
        _maintenance.ShowMaintenance(summary);
    }

    internal void ShowUpgrade(StoredServiceConfig config, string summary, bool needsProvisioning) =>
        _maintenance.ShowUpgrade(config, summary, needsProvisioning);

    internal void ShowUninstall(StoredServiceConfig config, bool removeSqlLogin, bool removeLogs) =>
        _maintenance.ShowUninstall(config, removeSqlLogin, removeLogs);

    internal void StartReconfigure(StoredServiceConfig config) => _maintenance.StartReconfigure(config);

    internal void StartUpgradeProvisioning(StoredServiceConfig config) => _maintenance.StartUpgradeProvisioning(config);

    internal void ShowCoreDatabasePageForTests() => ShowPage(WizardPages.Database);

    internal void SetCoreDatabaseFieldsForTests(string server, string database, string username, string password)
    {
        _database.Server.Text = server;
        _database.Database.Text = database;
        _database.Username.Text = username;
        _database.Password.Text = password;
    }

    internal bool IsTestConnectionEnabledForTests => _database.TestConnection.Enabled;

    internal bool IsNextEnabledForTests => _next.Enabled;

    internal string ConnectionStatusTextForTests => _database.Status.Text;

    internal string ErrorTextForTests => _error.Text;

    internal Task TestConnectionForTests() => _databaseFlow.TestAsync();

    private async Task AdvanceAsync()
    {
        _error.Text = "";
        if (!WizardCommit.TryApply(_page, _request, _location, _mode, _database, _databaseFlow.ApplyToRequest, out var error))
        {
            _error.Text = error;
            return;
        }

        if (_page == WizardPages.Database)
        {
            if (!_session.CanContinue(_database.Configuration))
            {
                _error.Text = "Test the Core database connection before continuing.";
                return;
            }

            await ProvisionAsync();
            return;
        }

        if (_page == WizardPages.Ready)
        {
            if (!_sqlReady)
            {
                _error.Text = "The Core database connection has not been provisioned.";
                return;
            }

            BeginRequested(InstallRequested);
            return;
        }

        ShowPage(_page + 1);
    }

    private async Task ProvisionAsync()
    {
        _busy = true;
        _sqlReady = false;
        ShowPage(WizardPages.Provision);
        var grantExisting = _maintenance.ReadyVerb == "Upgrade" && _maintenance.RetainExistingLogin;
        _provision.Status.Text = grantExisting
            ? "Granting the current procedures to the existing SQL login..."
            : "Creating the least-privilege SQL login...";
        if (_maintenance.RetainExistingLogin)
        {
            ConfigBackup = RuntimeConfigStore.Capture();
        }

        var provision = await Task.Run(() => grantExisting
            ? CoreSql.GrantExistingRuntimeLogin(_request)
            : CoreSql.Provision(_request, _maintenance.RetainExistingLogin));
        _busy = false;
        if (!provision.Succeeded)
        {
            _provision.Status.Text = provision.Message;
            _error.Text = provision.Message;
            RefreshNavigation();
            return;
        }

        _database.Password.Clear();
        _sqlReady = true;
        _ready.Summary.Text = InstallSummary.For(_request);
        ShowPage(WizardPages.Ready);
    }

    private void BeginRequested(EventHandler? requested)
    {
        _installing = true;
        ShowPage(WizardPages.Install);
        requested?.Invoke(this, EventArgs.Empty);
    }

    private void ShowPage(int index)
    {
        _page = index;
        _overlay = false;
        WizardNavigation.ShowPage(_pages, _overlayHost, index);
        RefreshNavigation();
    }

    private void ShowOverlay(Control body)
    {
        _overlay = true;
        WizardNavigation.ShowOverlay(_pages, _overlayHost, body);
        RefreshNavigation();
    }

    private void RefreshNavigation() =>
        WizardNavigation.Refresh(
            _page,
            _pages.Length,
            _overlay,
            _installing,
            _busy,
            _databaseFlow.Browsing,
            _detectionComplete,
            _sqlReady,
            _prerequisites.Passed,
            _session.CanTest,
            _page != WizardPages.Database || _session.CanContinue(_database.Configuration),
            _maintenance.ReadyVerb,
            _back,
            _next,
            _cancel,
            _database);
}
