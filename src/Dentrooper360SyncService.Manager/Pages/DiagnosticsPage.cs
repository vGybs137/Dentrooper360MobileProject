using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class DiagnosticsPage : UserControl
{
    public TextBox Output { get; } = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Font = ManagerTheme.Mono,
        WordWrap = false,
    };

    public event EventHandler? RunRequested;

    public DiagnosticsPage()
    {
        Font = ManagerTheme.Body;
        var commands = ManagerTheme.Toolbar();
        var run = ManagerTheme.Command("Run diagnostics");
        run.Click += (_, _) => RunRequested?.Invoke(this, EventArgs.Empty);
        commands.Controls.Add(run);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Diagnostics"), commands, Output);
        Controls.Add(body);
    }
}
