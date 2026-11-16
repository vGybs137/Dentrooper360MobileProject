using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Manager.Forms;
using Dentrooper360SyncService.Manager.Theming;
using Dentrooper360SyncService.Manager.Workspace;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class OverviewPage : UserControl
{
    private readonly Label _state = ValueLabel();
    private readonly Label _mode = ValueLabel();
    private readonly Label _interval = ValueLabel();
    private readonly Label _tenants = ValueLabel();
    private readonly Label _lastSync = ValueLabel();
    private readonly Label _lastError = ValueLabel();
    private readonly Button _start;
    private readonly Button _stop;
    private readonly Button _restart;

    private ManagerContext? _context;
    private ServicePage? _service;
    private ServiceStatusPresenter? _serviceStatus;
    private HostSummaryPresenter? _hostSummary;

    public CheckBox AutoRefresh { get; } = new()
    {
        Text = "Auto-refresh",
        Checked = true,
        AutoSize = true,
        Margin = new Padding(8, 4, 0, 8),
    };

    public event EventHandler? RefreshRequested;
    public event EventHandler? StartRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? RestartRequested;

    public OverviewPage()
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
        commands.Controls.Add(AutoRefresh);

        var fields = ManagerTheme.FieldGrid();
        ManagerTheme.AddField(fields, "Service", _state);
        ManagerTheme.AddField(fields, "Deployment mode", _mode);
        ManagerTheme.AddField(fields, "Sync interval", _interval);
        ManagerTheme.AddField(fields, "Tenants", _tenants);
        ManagerTheme.AddField(fields, "Last sync", _lastSync);
        ManagerTheme.AddField(fields, "Last error", _lastError);

        var body = new ScrollablePage();
        body.Add(ManagerTheme.PageTitle("Overview"));
        body.Add(commands);
        body.Add(fields);
        Controls.Add(body);
    }

    public void Attach(
        ManagerContext context,
        ServicePage service,
        ServiceStatusPresenter serviceStatus,
        HostSummaryPresenter hostSummary,
        ServiceCommandController commands)
    {
        _context = context;
        _service = service;
        _serviceStatus = serviceStatus;
        _hostSummary = hostSummary;
        RefreshRequested += (_, _) => context.RequestRefresh(false);
        StartRequested += (_, _) => _ = commands.RunAsync(ServiceControlCommand.Start);
        StopRequested += (_, _) => _ = commands.RunAsync(ServiceControlCommand.Stop);
        RestartRequested += (_, _) => _ = commands.RunAsync(ServiceControlCommand.Restart);
    }

    public void ShowServiceState(string text, Color color)
    {
        _state.Text = text;
        _state.ForeColor = color;
    }

    public void ShowHost(HostServiceConfig? host)
    {
        if (host is null)
        {
            _mode.Text = "(not installed)";
            _interval.Text = "—";
            return;
        }

        _mode.Text = host.DeploymentMode.ToString();
        var seconds = host.SyncIntervalSeconds ?? 0;
        _interval.Text = seconds > 0 ? $"{seconds} seconds" : "Not set";
    }

    public void SetCommandsEnabled(bool enabled)
    {
        _start.Enabled = enabled;
        _stop.Enabled = enabled;
        _restart.Enabled = enabled;
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var context = _context ?? throw new InvalidOperationException("Overview page is not attached.");
        var service = _service ?? throw new InvalidOperationException("Overview page is not attached.");
        var serviceStatus = _serviceStatus ?? throw new InvalidOperationException("Overview page is not attached.");
        var hostSummary = _hostSummary ?? throw new InvalidOperationException("Overview page is not attached.");

        context.Report("Loading overview…");
        Management.ServiceControl.SyncServiceStatus status;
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

        HostServiceConfig? host = null;
        var hostLoaded = false;
        try
        {
            host = (await context.Workspace.LoadHostAsync(cancellationToken)).Host;
            hostLoaded = true;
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
        }

        if (context.IsClosed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (hostLoaded)
        {
            if (service.HasUnsavedEdits && service.Host is not null)
            {
                hostSummary.Apply(host);
            }
            else
            {
                service.Bind(host);
            }
        }

        try
        {
            var tenants = (await context.Workspace.LoadTenantsAsync(cancellationToken)).Tenants;
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                var enabled = 0;
                foreach (var tenant in tenants)
                {
                    if (tenant.Index.Enabled)
                    {
                        enabled++;
                    }
                }

                _tenants.Text = $"{enabled} enabled / {tenants.Count} total";
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                _tenants.Text = "(error)";
                context.Report(ex.Message, error: true);
            }
        }

        if (context.IsClosed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var activity = await context.Workspace.LoadActivityAsync(cancellationToken);
            if (context.IsClosed || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            ShowActivity(activity.Status);
            context.Report($"Service: {status.State}");
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                _lastSync.Text = "Unavailable";
                _lastError.Text = ex.Message;
                _lastError.ForeColor = ManagerTheme.Error;
                context.Report(ex.Message, error: true);
            }
        }
    }

    private void ShowActivity(SyncStatusSnapshot snapshot)
    {
        var last = snapshot.History.Count == 0 ? null : snapshot.History[0];
        if (last is null)
        {
            _lastSync.Text = "No synchronizations yet";
            _lastSync.ForeColor = SystemColors.ControlText;
        }
        else
        {
            _lastSync.Text = $"{last.CompletedAt.LocalDateTime:g} — {last.CustomerId} — {last.Status}";
            _lastSync.ForeColor = last.Status == SyncRunStatus.Failed
                ? ManagerTheme.Error
                : SystemColors.ControlText;
        }

        SyncRunHistoryEntry? error = null;
        foreach (var entry in snapshot.History)
        {
            if (!string.IsNullOrWhiteSpace(entry.ErrorMessage))
            {
                error = entry;
                break;
            }
        }

        if (error is null)
        {
            _lastError.Text = "None";
            _lastError.ForeColor = SystemColors.ControlText;
        }
        else
        {
            _lastError.Text = $"{error.CompletedAt.LocalDateTime:g} — {error.CustomerId} — {error.ErrorMessage}";
            _lastError.ForeColor = ManagerTheme.Error;
        }
    }

    private static Label ValueLabel() => new()
    {
        AutoSize = true,
        Margin = new Padding(0, 8, 0, 0),
        Text = "—",
    };

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
