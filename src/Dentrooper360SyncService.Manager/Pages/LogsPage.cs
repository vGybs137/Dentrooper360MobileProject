using Dentrooper360SyncService.Management.Logging;
using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class LogsPage : UserControl
{
    public ListBox Files { get; } = new() { Dock = DockStyle.Fill };
    public TextBox Content { get; } = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Font = ManagerTheme.Mono,
        WordWrap = false,
    };

    public event EventHandler? RefreshRequested;
    public event EventHandler? OpenFolderRequested;
    public event EventHandler? SelectionChanged;

    public LogsPage()
    {
        Font = ManagerTheme.Body;
        Files.DisplayMember = nameof(ServiceLogFile.Name);
        Files.SelectedIndexChanged += (_, _) => SelectionChanged?.Invoke(this, EventArgs.Empty);

        var commands = ManagerTheme.Toolbar();
        commands.Controls.Add(Command("Refresh", () => RefreshRequested));
        commands.Controls.Add(Command("Open folder", () => OpenFolderRequested));

        var split = new RatioSplitContainer(0.28)
        {
            Orientation = Orientation.Vertical,
        };
        split.Panel1.Controls.Add(Files);
        split.Panel2.Controls.Add(Content);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Logs"), commands, split);
        Controls.Add(body);
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
