using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class TenantsPage : UserControl
{
    public ListView Tenants { get; } = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        View = View.Details,
    };

    public event EventHandler? RefreshRequested;
    public event EventHandler? AddRequested;
    public event EventHandler? EditRequested;
    public event EventHandler? ToggleRequested;
    public event EventHandler? RemoveRequested;
    public event EventHandler? SyncRequested;

    private readonly Label _empty = new()
    {
        Text = "No tenants registered.",
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Visible = false,
    };

    public TenantsPage()
    {
        Font = ManagerTheme.Body;
        Tenants.Columns.Add("Customer ID", 260);
        Tenants.Columns.Add("Enabled", 80);
        Tenants.Columns.Add("Product", 120);
        Tenants.Columns.Add("Server", 160);
        Tenants.Columns.Add("Database", 160);
        Tenants.Columns.Add("Secrets", 140);

        var commands = ManagerTheme.Toolbar();
        commands.Controls.Add(Command("Refresh", () => RefreshRequested));
        commands.Controls.Add(Command("Add", () => AddRequested));
        commands.Controls.Add(Command("Edit", () => EditRequested));
        commands.Controls.Add(Command("Enable/Disable", () => ToggleRequested));
        commands.Controls.Add(Command("Remove", () => RemoveRequested));
        commands.Controls.Add(Command("Sync now", () => SyncRequested));

        var listHost = new Panel { Dock = DockStyle.Fill };
        listHost.Controls.Add(Tenants);
        listHost.Controls.Add(_empty);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Tenants"), commands, listHost);
        Controls.Add(body);
    }

    public void ShowEmpty(bool empty)
    {
        _empty.Visible = empty;
        Tenants.Visible = !empty;
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
