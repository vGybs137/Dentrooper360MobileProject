namespace Dentrooper360SyncService.Wizard;

internal sealed class SetupWizardForm : Form
{
    private readonly SetupRequest _request;
    private readonly Panel[] _pages;
    private readonly Label _error = new() { AutoSize = false, ForeColor = Color.DarkRed, Height = 64 };
    private readonly Button _back = new() { Text = "Back", Width = 90 };
    private readonly Button _next = new() { Text = "Next", Width = 90 };
    private readonly Button _cancel = new() { Text = "Cancel", Width = 90 };
    private readonly ProgressBar _progress = new() { Minimum = 0, Maximum = 100, Width = 460 };
    private readonly Label _progressText = new() { AutoSize = false, Height = 40, Width = 460 };
    private readonly Label _finished = new() { AutoSize = false, Height = 80, Width = 460 };
    private readonly TextBox _folder = new() { Width = 460 };
    private readonly RadioButton _onPremise = new() { Text = "On-Premise", AutoSize = true };
    private readonly RadioButton _cloud = new() { Text = "Cloud", AutoSize = true };
    private readonly TextBox _server = new() { Width = 220 };
    private readonly TextBox _database = new() { Width = 220 };
    private readonly Button _browseServers = new() { Text = "Browse...", Width = 90 };
    private readonly Button _browseDatabases = new() { Text = "Browse...", Width = 90 };
    private readonly TextBox _user = new() { Width = 320 };
    private readonly TextBox _password = new() { Width = 320, UseSystemPasswordChar = true };
    private readonly Button _testConnection = new() { Text = "Test Connection", AutoSize = true };
    private readonly Label _connectionStatus = new() { AutoSize = true, Text = "Connection status: Not tested" };
    private readonly CoreDatabaseConfigurationSession _session;
    private readonly ICoreSqlBrowser _browser;
    private readonly Action<string>? _log;
    private readonly Label _summary = new() { AutoSize = false, Width = 460, Height = 180 };
    private readonly Label _provisionStatus = new() { AutoSize = false, Width = 460, Height = 100 };
    private const int PrerequisitesPageIndex = 1;
    private const int DatabasePageIndex = 4;
    private const int ProvisionPageIndex = 5;
    private const int ReadyPageIndex = 6;
    private const int InstallPageIndex = 7;
    private int _page;
    private bool _installing;
    private bool _busy;
    private bool _browsing;
    private bool _sqlReady;
    private bool _detectionComplete = true;
    private bool _retainExistingLogin;
    private bool _overlay;
    private string _readyVerb = "Install";
    private readonly Panel _overlayHost = new() { Dock = DockStyle.Fill, Visible = false };

    public event EventHandler? InstallRequested;
    public event EventHandler? RepairRequested;
    public event EventHandler? UpgradeRequested;
    public event EventHandler? UninstallRequested;

    public RuntimeConfigBackup? ConfigBackup { get; private set; }

    public bool RemoveSqlLogin { get; private set; }

    public bool RemoveInstallerLogs { get; private set; }

    public SetupWizardForm(SetupRequest request, ICoreDatabaseConnectionTester? connectionTester = null, Action<string>? log = null, ICoreSqlBrowser? browser = null)
    {
        _request = request;
        _log = log;
        _browser = browser ?? new OdbcCoreSqlBrowser();
        _session = new CoreDatabaseConfigurationSession(connectionTester ?? new OdbcCoreDatabaseConnectionTester(new SqlServerOdbcProbe()), log);
        Text = "Dentrooper 360 Synchronization Service";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 500);

        _folder.Text = request.InstallFolder;

        _pages =
        [
            Page("Welcome", "This wizard installs the Dentrooper 360 Synchronization Service.", new Label { Text = "The service runs in the background. The connection to the Core database is collected for both On-Premise and Cloud.", AutoSize = true, MaximumSize = new Size(460, 0) }),
            PrerequisitesPage(),
            LocationPage(),
            ModePage(),
            DatabasePage(),
            ProvisionPage(),
            ReadyPage(),
            ProgressPage(),
            FinishedPage(),
        ];

        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
        foreach (var page in _pages)
        {
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            content.Controls.Add(page);
        }

        _overlayHost.Visible = false;
        content.Controls.Add(_overlayHost);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(12, 8, 12, 8),
        };
        buttons.Controls.Add(_cancel);
        buttons.Controls.Add(_next);
        buttons.Controls.Add(_back);
        _error.Dock = DockStyle.Bottom;
        _error.Padding = new Padding(16, 0, 16, 0);

        Controls.Add(content);
        Controls.Add(_error);
        Controls.Add(buttons);

        _back.Click += (_, _) => ShowPage(_page - 1);
        _next.Click += (_, _) => _ = AdvanceAsync();
        _cancel.Click += (_, _) => Close();
        FormClosing += OnFormClosing;

        ShowPage(0);
    }

    public void SetProgress(int percent)
    {
        _progress.Value = Math.Clamp(percent, 0, 100);
        _progressText.Text = $"Installing... {_progress.Value}%";
    }

    public void SetProgressStatus(string message)
    {
        _progressText.Text = message;
    }

    public void ShowFinished(string message)
    {
        _installing = false;
        _finished.Text = message;
        _password.Clear();
        ShowPage(_pages.Length - 1);
    }

    private async Task AdvanceAsync()
    {
        _error.Text = "";
        if (!TryCommitPage())
        {
            return;
        }

        if (_page == DatabasePageIndex)
        {
            if (!_session.CanContinue(CurrentDatabaseConfiguration()))
            {
                _error.Text = "Test the Core database connection before continuing.";
                return;
            }

            await ProvisionAsync();
            return;
        }

        if (_page == ReadyPageIndex)
        {
            if (!_sqlReady)
            {
                _error.Text = "The Core database connection has not been provisioned.";
                return;
            }

            _installing = true;
            ShowPage(InstallPageIndex);
            InstallRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        ShowPage(_page + 1);
    }

    private async Task TestConnectionAsync()
    {
        _error.Text = "";
        ApplyDatabaseFields();
        var test = _session.TestAsync(CurrentDatabaseConfiguration());
        ShowConnectionStatus();
        RefreshNavigation();
        await test;
        ShowConnectionStatus();
        RefreshNavigation();
    }

    private void OnDatabaseFieldChanged(object? sender, EventArgs e)
    {
        _session.OnFieldsChanged(CurrentDatabaseConfiguration());
        ShowConnectionStatus();
        RefreshNavigation();
    }

    private void ShowConnectionStatus()
    {
        _connectionStatus.Text = $"Connection status: {_session.StatusText}";
        if (_session.Status == CoreDatabaseConnectionTestStatus.Failed && _session.FailureMessage is not null)
        {
            _error.Text = _session.FailureMessage;
        }
    }

    private CoreDatabaseConfiguration CurrentDatabaseConfiguration() =>
        new(_server.Text.Trim(), _database.Text.Trim(), _user.Text.Trim(), _password.Text);

    private void ApplyDatabaseFields()
    {
        var configuration = CurrentDatabaseConfiguration();
        _request.SqlServer = configuration.Server;
        _request.DatabaseName = configuration.Database;
        _request.ProvisioningUser = configuration.Username;
        _request.ProvisioningPassword = configuration.Password;
    }

    private async Task ProvisionAsync()
    {
        SetBusy(true);
        _sqlReady = false;
        ShowPage(ProvisionPageIndex);
        _provisionStatus.Text = "Creating the least-privilege SQL login...";
        if (_retainExistingLogin)
        {
            ConfigBackup = RuntimeConfigStore.Capture();
        }

        var provision = await Task.Run(() => CoreSql.Provision(_request, _retainExistingLogin));
        SetBusy(false);
        if (!provision.Succeeded)
        {
            _provisionStatus.Text = provision.Message;
            _error.Text = provision.Message;
            return;
        }

        _password.Clear();
        _sqlReady = true;
        var procedures = _request.SynchronizationProceduresApplied
            ? "EXECUTE was granted on the packaged synchronization procedures."
            : "Synchronization procedure scripts are not in this installer yet. The sync login was still created, with no procedure grants.";
        _summary.Text = $"""
            Folder: {_request.InstallFolder}
            Deployment mode: {(_request.DeploymentMode == DeploymentMode.OnPremise ? "On-Premise" : "Cloud")}
            SQL Server: {_request.SqlServer}
            Database: {_request.DatabaseName}
            Runtime SQL login: {_request.RuntimeSqlLogin}

            {procedures}
            The admin password was not saved. The runtime secret is stored for the service account.
            """;
        ShowPage(ReadyPageIndex);
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        RefreshNavigation();
    }

    private bool TryCommitPage()
    {
        switch (_page)
        {
            case 2:
                if (!SetupValidation.TryValidateInstallFolder(_folder.Text, out var folderError))
                {
                    _error.Text = folderError;
                    return false;
                }

                _request.InstallFolder = Path.GetFullPath(_folder.Text.Trim());
                return true;
            case 3:
                if (!_onPremise.Checked && !_cloud.Checked)
                {
                    _error.Text = "Select On-Premise or Cloud.";
                    return false;
                }

                _request.DeploymentMode = _onPremise.Checked ? DeploymentMode.OnPremise : DeploymentMode.Cloud;
                return true;
            case 4:
                ApplyDatabaseFields();
                if (!SetupValidation.TryValidateCoreDatabase(_request, out var databaseError))
                {
                    _error.Text = databaseError;
                    return false;
                }

                return true;
            default:
                return true;
        }
    }

    private void ShowPage(int index)
    {
        _page = index;
        _overlay = false;
        _overlayHost.Visible = false;
        for (var i = 0; i < _pages.Length; i++)
        {
            _pages[i].Visible = i == index;
        }

        RefreshNavigation();
    }

    private void RefreshNavigation()
    {
        _back.Enabled = !_overlay && _page > 0 && _page < InstallPageIndex && !_installing && !_busy;
        _next.Visible = !_overlay && _page < InstallPageIndex;
        _next.Text = _page == ReadyPageIndex ? _readyVerb : "Next";
        _cancel.Text = _page == _pages.Length - 1 ? "Close" : "Cancel";
        var databaseReady = _page != DatabasePageIndex || _session.CanContinue(CurrentDatabaseConfiguration());
        _next.Enabled = _detectionComplete
            && !_busy
            && _session.CanTest
            && databaseReady
            && (_page != PrerequisitesPageIndex || PrerequisitesPassed())
            && (_page != ProvisionPageIndex || _sqlReady);
        var idle = _session.CanTest && !_busy && !_installing && !_browsing;
        _testConnection.Enabled = idle;
        _browseServers.Enabled = idle;
        _browseDatabases.Enabled = idle;
        _cancel.Enabled = !_installing && !_busy;
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_installing)
        {
            e.Cancel = true;
        }
    }

    private Panel PrerequisitesPage()
    {
        var admin = IsAdministrator();
        var x64 = Environment.Is64BitOperatingSystem;
        var runtime = FindDotNet10Runtime();
        var odbcDriver = OdbcDriver18.IsInstalled();
        var body = new Label
        {
            AutoSize = false,
            Width = 460,
            Height = 220,
            Text = $"""
                Administrator: {(admin ? "Yes" : "No")}
                64-bit Windows: {(x64 ? "Yes" : "No")}
                .NET 10 runtime: {(runtime ?? "Not found")}
                {OdbcDriver18.Name}: {(odbcDriver ? "Installed" : "Not installed")}
                {(runtime is null ? "The .NET 10 runtime is not installed. Run Dentrooper360SyncServiceSetup.exe again so setup can install the .NET 10 desktop runtime." : "")}
                {(odbcDriver ? "" : OdbcConnectionTestInterpreter.DriverUnavailableMessage + " Install it, then run setup again.")}
                """,
        };
        var page = Page("Prerequisites", "Setup installs the .NET 10 desktop runtime when it is missing, then checks the machine before copying files.", body);
        page.Tag = admin && x64 && runtime is not null && odbcDriver;
        return page;
    }

    private bool PrerequisitesPassed() => _pages.Length > 1 && _pages[1].Tag is true;

    private Panel LocationPage()
    {
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        layout.Controls.Add(new Label { Text = "Installation folder", AutoSize = true });
        layout.Controls.Add(_folder);
        return Page("Installation location", "Files are installed for all users.", layout);
    }

    private Panel ModePage()
    {
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        layout.Controls.Add(_onPremise);
        layout.Controls.Add(_cloud);
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(460, 0),
            Text = "Both modes continue to Core database configuration.",
        });
        return Page("Deployment mode", "Choose how this agent is deployed.", layout);
    }

    private Panel DatabasePage()
    {
        var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Width = 480 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, "SQL Server", FieldWithBrowse(_server, _browseServers));
        AddRow(layout, "Database", FieldWithBrowse(_database, _browseDatabases));
        AddRow(layout, "Username", _user);
        AddRow(layout, "Password", _password);
        var stack = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        stack.Controls.Add(layout);
        stack.Controls.Add(_testConnection);
        stack.Controls.Add(_connectionStatus);
        _testConnection.Click += (_, _) => _ = TestConnectionAsync();
        _browseServers.Click += (_, _) => _ = BrowseServersAsync();
        _browseDatabases.Click += (_, _) => _ = BrowseDatabasesAsync();
        _server.TextChanged += OnDatabaseFieldChanged;
        _database.TextChanged += OnDatabaseFieldChanged;
        _user.TextChanged += OnDatabaseFieldChanged;
        _password.TextChanged += OnDatabaseFieldChanged;
        return Page("Core Database Configuration", "SQL Authentication is required for On-Premise and Cloud. This account provisions the database and is not saved as the service password.", stack);
    }

    private Panel ProvisionPage() => Page("SQL access", "The installer creates the service SQL login and checks its permissions.", _provisionStatus);

    private Panel ReadyPage() => Page("Ready to install", "Review the settings, then install the service.", _summary);

    private Panel ProgressPage()
    {
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        _progressText.Text = "Installing...";
        layout.Controls.Add(_progressText);
        layout.Controls.Add(_progress);
        return Page("Installing", "Copying files and registering the service.", layout);
    }

    private Panel FinishedPage() => Page("Complete", "Installation result.", _finished);

    private static Panel Page(string heading, string intro, Control body)
    {
        var page = new Panel();
        var title = new Label { Text = heading, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoSize = true, Dock = DockStyle.Top };
        var text = new Label { Text = intro, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 8, 0, 12), MaximumSize = new Size(500, 0) };
        body.Dock = DockStyle.Top;
        page.Controls.Add(body);
        page.Controls.Add(text);
        page.Controls.Add(title);
        return page;
    }

    private async Task BrowseServersAsync()
    {
        _browsing = true;
        _error.Text = "";
        RefreshNavigation();
        try
        {
            var result = await _browser.ListServersAsync(CancellationToken.None);
            ShowBrowseResult(result, "SQL Server", selected => _server.Text = selected);
        }
        finally
        {
            _browsing = false;
            RefreshNavigation();
        }
    }

    private async Task BrowseDatabasesAsync()
    {
        ApplyDatabaseFields();
        if (string.IsNullOrWhiteSpace(_request.SqlServer) || _request.SqlServer.Contains(';')
            || string.IsNullOrWhiteSpace(_request.ProvisioningUser) || _request.ProvisioningUser.Contains(';')
            || string.IsNullOrEmpty(_request.ProvisioningPassword))
        {
            _error.Text = "Enter the SQL Server, username, and password before browsing databases.";
            return;
        }

        _browsing = true;
        _error.Text = "";
        RefreshNavigation();
        try
        {
            var result = await _browser.ListDatabasesAsync(CurrentDatabaseConfiguration(), CancellationToken.None);
            ShowBrowseResult(result, "Database", selected => _database.Text = selected);
        }
        finally
        {
            _browsing = false;
            RefreshNavigation();
        }
    }

    private void ShowBrowseResult(SqlBrowseListResult result, string title, Action<string> apply)
    {
        if (!string.IsNullOrWhiteSpace(result.SafeDetail))
        {
            _log?.Invoke(result.SafeDetail);
        }

        if (!result.Succeeded)
        {
            _error.Text = result.Message;
            return;
        }

        var selected = PickName(this, title, result.Names);
        if (selected is not null)
        {
            apply(selected);
        }
    }

    private static string? PickName(IWin32Window owner, string title, IReadOnlyList<string> names)
    {
        using var dialog = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(360, 300),
        };
        var list = new ListBox { Dock = DockStyle.Fill };
        foreach (var name in names)
        {
            list.Items.Add(name);
        }

        if (list.Items.Count > 0)
        {
            list.SelectedIndex = 0;
        }

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 40,
            Padding = new Padding(8),
        };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 80 };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        dialog.Controls.Add(list);
        dialog.Controls.Add(buttons);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        list.DoubleClick += (_, _) =>
        {
            if (list.SelectedItem is not null)
            {
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            }
        };
        return dialog.ShowDialog(owner) == DialogResult.OK ? list.SelectedItem as string : null;
    }

    private static Control FieldWithBrowse(TextBox field, Button browse)
    {
        var host = new TableLayoutPanel { ColumnCount = 2, Width = 320, Height = 28, Margin = new Padding(0) };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        field.Dock = DockStyle.Fill;
        field.Margin = new Padding(0, 2, 6, 2);
        browse.Dock = DockStyle.Fill;
        browse.Margin = new Padding(0, 2, 0, 2);
        host.Controls.Add(field, 0, 0);
        host.Controls.Add(browse, 1, 0);
        return host;
    }

    private static void AddRow(TableLayoutPanel layout, string label, Control editor)
    {
        var row = layout.RowCount;
        layout.RowCount = row + 1;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 8, 0, 0) }, 0, row);
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        editor.Margin = new Padding(0, 4, 0, 4);
        layout.Controls.Add(editor, 1, row);
    }

    private static bool IsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    internal void ShowProgress(string message)
    {
        _installing = true;
        SetProgressStatus(message);
        ShowPage(InstallPageIndex);
    }

    internal WizardApply ApplyKind => _readyVerb switch
    {
        "Upgrade" => WizardApply.Upgrade,
        "Apply" => WizardApply.Reconfigure,
        _ => WizardApply.Fresh,
    };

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
        _readyVerb = "Install";
        ShowOverlay(MaintenanceChoices(summary));
    }

    internal void ShowUpgrade(StoredServiceConfig config, string summary, bool needsProvisioning)
    {
        _readyVerb = "Upgrade";
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        layout.Controls.Add(Note(summary));
        var action = new Button
        {
            Text = needsProvisioning ? "Continue" : "Upgrade",
            AutoSize = true,
            Margin = new Padding(0, 16, 0, 0),
        };
        action.Click += (_, _) =>
        {
            if (needsProvisioning)
            {
                StartUpgradeProvisioning(config);
                return;
            }

            config.ApplyTo(_request);
            _installing = true;
            ShowPage(InstallPageIndex);
            UpgradeRequested?.Invoke(this, EventArgs.Empty);
        };
        layout.Controls.Add(action);
        ShowOverlay(layout);
    }

    internal void ShowUninstall(StoredServiceConfig config, bool removeSqlLogin, bool removeLogs)
    {
        RemoveSqlLogin = removeSqlLogin;
        RemoveInstallerLogs = removeLogs;
        var removeLogin = new CheckBox { Text = "Remove the generated SQL login", AutoSize = true, Checked = removeSqlLogin };
        var removeLogFiles = new CheckBox { Text = "Remove installer logs", AutoSize = true, Checked = removeLogs };
        var credentials = new Panel { AutoSize = true, Visible = removeSqlLogin };
        var user = new TextBox { Width = 280 };
        var password = new TextBox { Width = 280, UseSystemPasswordChar = true };
        var fields = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        fields.Controls.Add(new Label { Text = $"SQL Server: {config.Server}", AutoSize = true });
        fields.Controls.Add(new Label { Text = $"Database: {config.Database}", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        fields.Controls.Add(new Label { Text = "Provisioning username", AutoSize = true, Margin = new Padding(0, 12, 0, 0) });
        fields.Controls.Add(user);
        fields.Controls.Add(new Label { Text = "Provisioning password", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        fields.Controls.Add(password);
        credentials.Controls.Add(fields);
        removeLogin.CheckedChanged += (_, _) =>
        {
            credentials.Visible = removeLogin.Checked;
            RemoveSqlLogin = removeLogin.Checked;
        };
        removeLogFiles.CheckedChanged += (_, _) => RemoveInstallerLogs = removeLogFiles.Checked;
        var uninstall = new Button { Text = "Uninstall", AutoSize = true, Margin = new Padding(0, 16, 0, 0) };
        uninstall.Click += (_, _) =>
        {
            _error.Text = "";
            if (removeLogin.Checked && (string.IsNullOrWhiteSpace(user.Text) || password.Text.Length == 0))
            {
                _error.Text = "Enter the SQL account that can remove the generated login. The database will not be dropped.";
                return;
            }

            config.ApplyTo(_request);
            _request.ProvisioningUser = user.Text.Trim();
            _request.ProvisioningPassword = password.Text;
            password.Clear();
            _installing = true;
            ShowPage(InstallPageIndex);
            UninstallRequested?.Invoke(this, EventArgs.Empty);
        };
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        layout.Controls.Add(Note("Uninstall removes the Windows service and local runtime secret. The Core database and its data stay in place unless you also remove the generated SQL login."));
        layout.Controls.Add(removeLogin);
        layout.Controls.Add(removeLogFiles);
        layout.Controls.Add(credentials);
        layout.Controls.Add(uninstall);
        ShowOverlay(layout);
    }

    internal void StartReconfigure(StoredServiceConfig config)
    {
        config.ApplyTo(_request);
        _retainExistingLogin = true;
        _readyVerb = "Apply";
        if (config.DeploymentMode == DeploymentMode.Cloud)
        {
            _cloud.Checked = true;
        }
        else
        {
            _onPremise.Checked = true;
        }

        _server.Text = config.Server;
        _database.Text = config.Database;
        _connectionStatus.Text = "Connection status: Not tested";
        ShowPage(3);
    }

    internal void StartUpgradeProvisioning(StoredServiceConfig config)
    {
        config.ApplyTo(_request);
        _retainExistingLogin = true;
        _readyVerb = "Upgrade";
        _server.Text = config.Server;
        _database.Text = config.Database;
        _connectionStatus.Text = $"Current runtime SQL login: {config.RuntimeSqlLogin}. Enter the provisioning account.";
        ShowPage(DatabasePageIndex);
    }

    private void ShowOverlay(Control body)
    {
        _overlay = true;
        foreach (var page in _pages)
        {
            page.Visible = false;
        }

        _overlayHost.Controls.Clear();
        body.Dock = DockStyle.Fill;
        _overlayHost.Controls.Add(body);
        _overlayHost.Visible = true;
        _overlayHost.BringToFront();
        RefreshNavigation();
    }

    private Control MaintenanceChoices(string summary)
    {
        var repair = new Button { Text = "Repair", Width = 160 };
        var reconfigure = new Button { Text = "Reconfigure", Width = 160, Margin = new Padding(0, 8, 0, 0) };
        var uninstall = new Button { Text = "Uninstall", Width = 160, Margin = new Padding(0, 8, 0, 0) };
        repair.Click += (_, _) =>
        {
            _installing = true;
            ShowPage(InstallPageIndex);
            RepairRequested?.Invoke(this, EventArgs.Empty);
        };
        reconfigure.Click += (_, _) => BeginReconfigure();
        uninstall.Click += (_, _) => ShowUninstall(StoredServiceConfig.Read(), RemoveSqlLogin, RemoveInstallerLogs);
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        layout.Controls.Add(Note(summary));
        layout.Controls.Add(repair);
        layout.Controls.Add(reconfigure);
        layout.Controls.Add(uninstall);
        return layout;
    }

    private void BeginReconfigure()
    {
        var config = StoredServiceConfig.Read();
        if (!config.IsValid)
        {
            _error.Text = "The stored service configuration is missing or corrupt.";
            return;
        }

        StartReconfigure(config);
    }

    private static Label Note(string text) => new()
    {
        AutoSize = true,
        MaximumSize = new Size(460, 0),
        Text = text,
    };

    internal void ShowCoreDatabasePageForTests() => ShowPage(DatabasePageIndex);

    internal void SetCoreDatabaseFieldsForTests(string server, string database, string username, string password)
    {
        _server.Text = server;
        _database.Text = database;
        _user.Text = username;
        _password.Text = password;
    }

    internal bool IsTestConnectionEnabledForTests => _testConnection.Enabled;

    internal bool IsNextEnabledForTests => _next.Enabled;

    internal string ConnectionStatusTextForTests => _connectionStatus.Text;

    internal string ErrorTextForTests => _error.Text;

    internal Task TestConnectionForTests() => TestConnectionAsync();

    private static string? FindDotNet10Runtime()
    {
        var shared = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.NETCore.App");
        if (!Directory.Exists(shared))
        {
            return null;
        }

        return Directory.GetDirectories(shared)
            .Select(Path.GetFileName)
            .Where(name => name is not null && name.StartsWith("10.", StringComparison.Ordinal))
            .OrderDescending()
            .FirstOrDefault();
    }
}
