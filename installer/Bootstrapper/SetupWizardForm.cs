namespace Dentrooper360SyncService.Wizard;

internal sealed class SetupWizardForm : Form
{
    private readonly SetupRequest _request;
    private readonly Panel[] _pages;
    private readonly Label _error = new() { AutoSize = false, ForeColor = Color.DarkRed, Height = 36 };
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
    private readonly ComboBox _auth = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
    private readonly TextBox _user = new() { Width = 320 };
    private readonly TextBox _password = new() { Width = 320, UseSystemPasswordChar = true };
    private readonly Label _summary = new() { AutoSize = false, Width = 460, Height = 160 };
    private int _page;
    private bool _installing;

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

        _auth.Items.AddRange(["SQL Server authentication", "Windows authentication"]);
        _auth.SelectedIndex = 0;
        _auth.SelectedIndexChanged += (_, _) => UpdateAuthenticationFields();
        _folder.Text = request.InstallFolder;

        _pages =
        [
            Page("Welcome", "This wizard installs the Dentrooper 360 Synchronization Service.", new Label { Text = "The service runs in the background. The connection to the Core database is collected for both On-Premise and Cloud.", AutoSize = true, MaximumSize = new Size(460, 0) }),
            PrerequisitesPage(),
            LocationPage(),
            ModePage(),
            DatabasePage(),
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
        _next.Click += (_, _) => Advance();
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

    private void Advance()
    {
        _error.Text = "";
        if (!TryCommitPage())
        {
            return;
        }

        if (_page == 5)
        {
            _installing = true;
            ShowPage(6);
            InstallRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        ShowPage(_page + 1);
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
                _request.ProvisioningAuthentication = _auth.SelectedIndex == 1
                    ? ProvisioningAuthentication.Windows
                    : ProvisioningAuthentication.SqlServer;
                _request.ProvisioningUser = _request.ProvisioningAuthentication == ProvisioningAuthentication.SqlServer
                    ? _user.Text.Trim()
                    : "";
                _request.ProvisioningPassword = _request.ProvisioningAuthentication == ProvisioningAuthentication.SqlServer
                    ? _password.Text
                    : "";
                if (!SetupValidation.TryValidateCoreDatabase(_request, out var databaseError))
                {
                    _error.Text = databaseError;
                    return false;
                }

                _summary.Text = $"""
                    Folder: {_request.InstallFolder}
                    Deployment mode: {(_request.DeploymentMode == DeploymentMode.OnPremise ? "On-Premise" : "Cloud")}
                    SQL Server: {_request.SqlServer}
                    Database: {_request.DatabaseName}
                    Provisioning authentication: {(_request.ProvisioningAuthentication == ProvisioningAuthentication.SqlServer ? "SQL Server" : "Windows")}

                    The connection test and SQL provisioning run in the next installation step. The provisioning password is not saved with the service.
                    """;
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

        _back.Enabled = index > 0 && index < 6 && !_installing;
        _next.Visible = index < 6;
        _next.Text = index == 5 ? "Install" : "Next";
        _cancel.Text = index == _pages.Length - 1 ? "Close" : "Cancel";
        _next.Enabled = index != 1 || PrerequisitesPassed();
        _cancel.Enabled = !_installing;
        if (index == 1)
        {
            _next.Enabled = PrerequisitesPassed();
        }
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
        AddRow(layout, "Authentication", _auth);
        AddRow(layout, "Username", _user);
        AddRow(layout, "Password", _password);
        return Page("Core database", "These settings are required for On-Premise and Cloud.", layout);
    }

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

    private void UpdateAuthenticationFields()
    {
        var sql = _auth.SelectedIndex == 0;
        _user.Enabled = sql;
        _password.Enabled = sql;
        if (!sql)
        {
            _user.Clear();
            _password.Clear();
            _request.ClearProvisioningPassword();
        }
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
