using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class ActivityPage : UserControl
{
    public Label StatusMessage { get; } = new()
    {
        AutoSize = true,
        MinimumSize = new Size(8, 0),
        Margin = new Padding(0, 6, 12, 8),
    };
    public CheckBox AutoRefresh { get; } = new()
    {
        Text = "Auto-refresh",
        Checked = true,
        AutoSize = true,
        Margin = new Padding(8, 4, 0, 8),
    };

    public ListView Tenants { get; } = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        View = View.Details,
    };

    public ListView History { get; } = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        View = View.Details,
    };

    public event EventHandler? RefreshRequested;
    public event EventHandler? SyncRequested;

    public ActivityPage()
    {
        Font = ManagerTheme.Body;
        Tenants.Columns.Add("Customer ID", 240);
        Tenants.Columns.Add("In flight", 80);
        Tenants.Columns.Add("License", 90);
        Tenants.Columns.Add("License detail", 180);
        Tenants.Columns.Add("Last sync", 100);
        Tenants.Columns.Add("Last error", 220);

        History.Columns.Add("Completed", 160);
        History.Columns.Add("Customer ID", 220);
        History.Columns.Add("Status", 90);
        History.Columns.Add("Created", 70);
        History.Columns.Add("Updated", 70);
        History.Columns.Add("Failed", 70);
        History.Columns.Add("Error", 240);

        var commands = ManagerTheme.Toolbar();
        commands.Controls.Add(StatusMessage);
        commands.Controls.Add(Command("Refresh", () => RefreshRequested));
        commands.Controls.Add(Command("Sync now", () => SyncRequested));
        commands.Controls.Add(AutoRefresh);

        var split = new RatioSplitContainer(0.55)
        {
            Orientation = Orientation.Horizontal,
        };
        split.Panel1.Controls.Add(Tenants);
        split.Panel2.Controls.Add(History);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Activity"), commands, split);
        Controls.Add(body);
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
