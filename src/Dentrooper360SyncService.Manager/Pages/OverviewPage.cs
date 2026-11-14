using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class OverviewPage : UserControl
{
    public Label StateValue { get; } = ValueLabel();
    public Label ModeValue { get; } = ValueLabel();
    public Label IntervalValue { get; } = ValueLabel();
    public Label TenantsValue { get; } = ValueLabel();
    public Label LastSyncValue { get; } = ValueLabel();
    public Label LastErrorValue { get; } = ValueLabel();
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

    private readonly Button _start;
    private readonly Button _stop;
    private readonly Button _restart;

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
        ManagerTheme.AddField(fields, "Service", StateValue);
        ManagerTheme.AddField(fields, "Deployment mode", ModeValue);
        ManagerTheme.AddField(fields, "Sync interval", IntervalValue);
        ManagerTheme.AddField(fields, "Tenants", TenantsValue);
        ManagerTheme.AddField(fields, "Last sync", LastSyncValue);
        ManagerTheme.AddField(fields, "Last error", LastErrorValue);

        var body = new ScrollablePage();
        body.Add(ManagerTheme.PageTitle("Overview"));
        body.Add(commands);
        body.Add(fields);
        Controls.Add(body);
    }

    public void SetCommandsEnabled(bool enabled)
    {
        _start.Enabled = enabled;
        _stop.Enabled = enabled;
        _restart.Enabled = enabled;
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
