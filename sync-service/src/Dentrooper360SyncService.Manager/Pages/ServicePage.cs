using System.ComponentModel;
using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.ServiceControl;
using Dentrooper360SyncService.Manager.Forms;
using Dentrooper360SyncService.Manager.Theming;
using Dentrooper360SyncService.Manager.Workspace;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class ServicePage : UserControl
{
    private readonly Label _state = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 8) };
    private readonly Label _mode = new() { AutoSize = true };
    private readonly NumericUpDown _maxConcurrent = new() { Minimum = 0, Maximum = 128, Width = 88 };
    private readonly NumericUpDown _syncInterval = new() { Minimum = 0, Maximum = 86400, Width = 88 };
    private readonly TextBox _server = new();
    private readonly TextBox _database = new();
    private readonly TextBox _login = new();
    private readonly TextBox _clinicUrl = new();
    private readonly TextBox _sqlPassword = new() { UseSystemPasswordChar = true };
    private readonly TextBox _clinicKey = new() { UseSystemPasswordChar = true };
    private readonly Label _secrets = new() { AutoSize = true };
    private readonly Button _start;
    private readonly Button _stop;
    private readonly Button _restart;
    private bool _trackEdits;
    private bool _binding;

    private ManagerContext? _context;
    private ServiceStatusPresenter? _serviceStatus;
    private HostSummaryPresenter? _hostSummary;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public HostServiceConfig? Host { get; private set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasUnsavedEdits { get; private set; }

    public event EventHandler? RefreshRequested;
    public event EventHandler? StartRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? RestartRequested;
    public event EventHandler? SaveRequested;

    public ServicePage()
    {
        Font = ManagerTheme.Body;
        var commands = ManagerTheme.Toolbar();
        commands.Controls.Add(Command("Refresh", () => RefreshRequested));
        _start = Command("Start", () => StartRequested);
        _stop = Command("Stop", () => StopRequested);
        _restart = Command("Restart", () => RestartRequested);
        commands.Controls.Add(_start);
        commands.Controls.Add(_stop);
        commands.Controls.Add(_restart);

        var fields = ManagerTheme.FieldGrid();
        ManagerTheme.AddField(fields, "Deployment mode", _mode);
        ManagerTheme.AddField(fields, "Max concurrent", _maxConcurrent);
        ManagerTheme.AddField(fields, "Sync interval (sec)", _syncInterval);
        ManagerTheme.AddField(fields, "SQL Server", _server);
        ManagerTheme.AddField(fields, "Database", _database);
        ManagerTheme.AddField(fields, "Runtime SQL login", _login);
        ManagerTheme.AddField(fields, "Clinic API URL", _clinicUrl);
        ManagerTheme.AddField(fields, "SQL password", _sqlPassword);
        ManagerTheme.AddField(fields, "Clinic API key", _clinicKey);
        ManagerTheme.AddField(fields, "Secrets", _secrets);

        var saveBar = ManagerTheme.Toolbar();
        var save = ManagerTheme.Command("Save host settings");
        save.Click += (_, _) => SaveRequested?.Invoke(this, EventArgs.Empty);
        saveBar.Controls.Add(save);

        var body = new ScrollablePage();
        body.Add(ManagerTheme.PageTitle("Service"));
        body.Add(ManagerTheme.SectionTitle("Control"));
        body.Add(_state);
        body.Add(commands);
        body.Add(ManagerTheme.SectionTitle("Host configuration"));
        body.Add(new Label
        {
            Text = "Leave the SQL password blank to keep the stored secret. Every tenant uses http://127.0.0.1:5184 and the same clinic API key.",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Padding = new Padding(0, 4, 0, 8),
        });
        body.Add(fields);
        body.Add(saveBar);
        Controls.Add(body);
        WatchEditors();
    }

    public void Attach(
        ManagerContext context,
        ServiceStatusPresenter serviceStatus,
        HostSummaryPresenter hostSummary,
        ServiceCommandController commands)
    {
        _context = context;
        _serviceStatus = serviceStatus;
        _hostSummary = hostSummary;
        RefreshRequested += (_, _) => context.RequestRefresh(false);
        StartRequested += (_, _) => _ = commands.RunAsync(ServiceControlCommand.Start);
        StopRequested += (_, _) => _ = commands.RunAsync(ServiceControlCommand.Stop);
        RestartRequested += (_, _) => _ = commands.RunAsync(ServiceControlCommand.Restart);
        SaveRequested += (_, _) => _ = SaveAsync();
    }

    public void BeginTrackingEdits() => _trackEdits = true;

    public void ShowState(string text) => _state.Text = text;

    public void SetCommandsEnabled(bool enabled)
    {
        _start.Enabled = enabled;
        _stop.Enabled = enabled;
        _restart.Enabled = enabled;
    }

    public void Bind(HostServiceConfig? host)
    {
        var hostSummary = _hostSummary ?? throw new InvalidOperationException("Service page is not attached.");
        _binding = true;
        try
        {
            Host = host;
            hostSummary.Apply(Host);
            if (Host is null)
            {
                _mode.Text = "(not installed / missing config)";
                _maxConcurrent.Value = 0;
                _syncInterval.Value = 0;
                _server.Text = "";
                _database.Text = "";
                _login.Text = "";
                _clinicUrl.Text = "";
                _sqlPassword.Text = "";
                _clinicKey.Text = "";
                _secrets.Text = "n/a";
                return;
            }

            _mode.Text = Host.DeploymentMode.ToString();
            _maxConcurrent.Value = Host.MaxConcurrentTenants ?? 0;
            _syncInterval.Value = Host.SyncIntervalSeconds ?? 0;
            _server.Text = Host.Server;
            _database.Text = Host.Database;
            _login.Text = Host.RuntimeSqlLogin;
            _clinicUrl.Text = Host.ClinicApiUrl ?? "";
            _sqlPassword.Text = "";
            _clinicKey.Text = "";
            _secrets.Text = $"SQL={(Host.RuntimeSqlSecretPresent ? "yes" : "no")}; API={(Host.ClinicApiSecretPresent ? "yes" : "no")}";

            var onPrem = Host.DeploymentMode == HostDeploymentMode.OnPremise;
            _server.Enabled = onPrem;
            _database.Enabled = onPrem;
            _login.Enabled = onPrem;
        }
        finally
        {
            _binding = false;
            HasUnsavedEdits = false;
        }
    }

    public async Task RefreshAsync(CancellationToken cancellationToken, bool preserveHostEdits)
    {
        var context = _context ?? throw new InvalidOperationException("Service page is not attached.");
        var serviceStatus = _serviceStatus ?? throw new InvalidOperationException("Service page is not attached.");

        context.Report("Loading service…");
        SyncServiceStatus status;
        try
        {
            status = (await context.Workspace.GetServiceStatusAsync(cancellationToken)).Status;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                serviceStatus.ShowUnavailable(ex.Message);
                context.Report(ex.Message, error: true);
            }

            return;
        }

        if (context.IsClosed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        serviceStatus.Bind(status);
        if (preserveHostEdits && HasUnsavedEdits && Host is not null)
        {
            context.Report($"Service: {status.State}");
            return;
        }

        HostServiceConfig? host;
        try
        {
            host = (await context.Workspace.LoadHostAsync(cancellationToken)).Host;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                _mode.Text = "(error)";
                context.Report(ex.Message, error: true);
            }

            return;
        }

        if (context.IsClosed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        Bind(host);
        context.Report($"Service: {status.State}");
    }

    private async Task SaveAsync()
    {
        var context = _context ?? throw new InvalidOperationException("Service page is not attached.");
        if (Host is null)
        {
            context.Info("No service-config.json found to update.");
            return;
        }

        try
        {
            var sqlPassword = string.IsNullOrWhiteSpace(_sqlPassword.Text) ? null : _sqlPassword.Text;
            var clinicKey = string.IsNullOrWhiteSpace(_clinicKey.Text) ? null : _clinicKey.Text;
            var updated = new HostServiceConfig
            {
                DeploymentMode = Host.DeploymentMode,
                Server = _server.Text.Trim(),
                Database = _database.Text.Trim(),
                RuntimeSqlLogin = _login.Text.Trim(),
                ProvisioningSchemaVersion = Host.ProvisioningSchemaVersion,
                ClinicApiUrl = string.IsNullOrWhiteSpace(_clinicUrl.Text) ? null : _clinicUrl.Text.Trim(),
                ClinicCustomerId = Host.ClinicCustomerId,
                MaxConcurrentTenants = _maxConcurrent.Value <= 0 ? null : (int)_maxConcurrent.Value,
                SyncIntervalSeconds = _syncInterval.Value <= 0 ? null : (int)_syncInterval.Value,
                RuntimeSqlSecretPresent = Host.RuntimeSqlSecretPresent,
                ClinicApiSecretPresent = Host.ClinicApiSecretPresent,
            };
            var cachesStale = sqlPassword is not null
                || clinicKey is not null
                || Dentrooper360SyncService.Management.Configuration.Security.ClinicRefreshStateStore.HasBlockedOrUnreadableCredential(
                    context.Workspace.RootDirectory)
                || !string.Equals(Host.Server, updated.Server, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Host.Database, updated.Database, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Host.RuntimeSqlLogin, updated.RuntimeSqlLogin, StringComparison.Ordinal)
                || !string.Equals(Host.ClinicApiUrl ?? "", updated.ClinicApiUrl ?? "", StringComparison.OrdinalIgnoreCase);

            await context.CancelRefreshAsync();
            var saved = await context.Workspace.SaveHostAsync(updated, sqlPassword, clinicKey, cachesStale);
            await RefreshAsync(CancellationToken.None, preserveHostEdits: false);
            context.Info(string.Join(Environment.NewLine, saved.Notes));
        }
        catch (Exception ex)
        {
            context.Error(ex.Message);
        }
    }

    private void WatchEditors()
    {
        void MarkDirty(object? sender, EventArgs e)
        {
            if (_trackEdits && !_binding)
            {
                HasUnsavedEdits = true;
            }
        }

        _server.TextChanged += MarkDirty;
        _database.TextChanged += MarkDirty;
        _login.TextChanged += MarkDirty;
        _clinicUrl.TextChanged += MarkDirty;
        _sqlPassword.TextChanged += MarkDirty;
        _clinicKey.TextChanged += MarkDirty;
        _maxConcurrent.ValueChanged += MarkDirty;
        _syncInterval.ValueChanged += MarkDirty;
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
