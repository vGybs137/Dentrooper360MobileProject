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
    private readonly TextBox _server = new() { Width = 320 };
    private readonly TextBox _database = new() { Width = 320 };
    private readonly TextBox _user = new() { Width = 320 };
    private readonly TextBox _password = new() { Width = 320, UseSystemPasswordChar = true };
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
    private bool _sqlReady;

    public event EventHandler? InstallRequested;

    public SetupWizardForm(SetupRequest request)
    {
        _request = request;
        Text = "Dentrooper 360 Synchronization Service";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 420);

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

    public void ShowFinished(string message)
    {
        _installing = false;
        _finished.Text = message;
        _request.ClearProvisioningPassword();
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
            await TestAndProvisionAsync();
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

    private async Task TestAndProvisionAsync()
    {
        SetBusy(true);
        _error.Text = "Testing the Core database connection...";
        _sqlReady = false;
        var test = await Task.Run(() => CoreSql.TestProvisioningConnection(_request));
        if (!test.Succeeded)
        {
            SetBusy(false);
            _error.Text = test.Message;
            return;
        }

        ShowPage(ProvisionPageIndex);
        _provisionStatus.Text = "Creating the least-privilege SQL login...";
        var provision = await Task.Run(() => CoreSql.Provision(_request));
        SetBusy(false);
        if (!provision.Succeeded)
        {
            _provisionStatus.Text = provision.Message;
            _error.Text = provision.Message;
            return;
        }

        _request.ClearProvisioningPassword();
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
        _back.Enabled = !busy && _page > 0 && _page < InstallPageIndex && !_installing;
        _next.Enabled = !busy && (_page != PrerequisitesPageIndex || PrerequisitesPassed()) && (_page != ProvisionPageIndex || _sqlReady);
        _cancel.Enabled = !busy && !_installing;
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
                _request.SqlServer = _server.Text.Trim();
                _request.DatabaseName = _database.Text.Trim();
                _request.ProvisioningUser = _user.Text.Trim();
                _request.ProvisioningPassword = _password.Text;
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
        for (var i = 0; i < _pages.Length; i++)
        {
            _pages[i].Visible = i == index;
        }

        _back.Enabled = index > 0 && index < InstallPageIndex && !_installing && !_busy;
        _next.Visible = index < InstallPageIndex;
        _next.Text = index == ReadyPageIndex ? "Install" : "Next";
        _cancel.Text = index == _pages.Length - 1 ? "Close" : "Cancel";
        _next.Enabled = !_busy
            && (index != PrerequisitesPageIndex || PrerequisitesPassed())
            && (index != ProvisionPageIndex || _sqlReady);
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
        var body = new Label
        {
            AutoSize = false,
            Width = 460,
            Height = 140,
            Text = $"""
                Administrator: {(admin ? "Yes" : "No")}
                64-bit Windows: {(x64 ? "Yes" : "No")}
                .NET 10 runtime: {(runtime ?? "Not found")}
                """,
        };
        var page = Page("Prerequisites", "The installer checks the machine before copying files.", body);
        page.Tag = admin && x64 && runtime is not null;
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
        AddRow(layout, "SQL Server", _server);
        AddRow(layout, "Database", _database);
        AddRow(layout, "Admin login", _user);
        AddRow(layout, "Admin password", _password);
        return Page("Core database", "SQL Authentication is required for On-Premise and Cloud. This admin account is used only to provision the database.", layout);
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
