using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class ServicePage : UserControl
{
    public Label StateLabel { get; } = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 8) };
    public Label Mode { get; } = new() { AutoSize = true };
    public NumericUpDown MaxConcurrent { get; } = new() { Minimum = 0, Maximum = 128, Width = 88 };
    public NumericUpDown SyncInterval { get; } = new() { Minimum = 0, Maximum = 86400, Width = 88 };
    public TextBox Server { get; } = new();
    public TextBox Database { get; } = new();
    public TextBox Login { get; } = new();
    public TextBox ClinicUrl { get; } = new();
    public TextBox SqlPassword { get; } = new() { UseSystemPasswordChar = true };
    public TextBox ClinicKey { get; } = new() { UseSystemPasswordChar = true };
    public Label Secrets { get; } = new() { AutoSize = true };

    public event EventHandler? RefreshRequested;
    public event EventHandler? StartRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? RestartRequested;
    public event EventHandler? SaveRequested;

    private readonly Button _start;
    private readonly Button _stop;
    private readonly Button _restart;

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
        ManagerTheme.AddField(fields, "Deployment mode", Mode);
        ManagerTheme.AddField(fields, "Max concurrent", MaxConcurrent);
        ManagerTheme.AddField(fields, "Sync interval (sec)", SyncInterval);
        ManagerTheme.AddField(fields, "SQL Server", Server);
        ManagerTheme.AddField(fields, "Database", Database);
        ManagerTheme.AddField(fields, "Runtime SQL login", Login);
        ManagerTheme.AddField(fields, "Clinic API URL", ClinicUrl);
        ManagerTheme.AddField(fields, "SQL password", SqlPassword);
        ManagerTheme.AddField(fields, "Clinic API key", ClinicKey);
        ManagerTheme.AddField(fields, "Secrets", Secrets);

        var saveBar = ManagerTheme.Toolbar();
        var save = ManagerTheme.Command("Save host settings");
        save.Click += (_, _) => SaveRequested?.Invoke(this, EventArgs.Empty);
        saveBar.Controls.Add(save);

        var body = new ScrollablePage();
        body.Add(ManagerTheme.PageTitle("Service"));
        body.Add(ManagerTheme.SectionTitle("Control"));
        body.Add(StateLabel);
        body.Add(commands);
        body.Add(ManagerTheme.SectionTitle("Host configuration"));
        body.Add(new Label
        {
            Text = "Leave a password or API key blank to keep the stored secret.",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Padding = new Padding(0, 4, 0, 8),
        });
        body.Add(fields);
        body.Add(saveBar);
        Controls.Add(body);
    }

    public void SetCommandsEnabled(bool enabled)
    {
        _start.Enabled = enabled;
        _stop.Enabled = enabled;
        _restart.Enabled = enabled;
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
