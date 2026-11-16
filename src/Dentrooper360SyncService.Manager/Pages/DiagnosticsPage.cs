using Dentrooper360SyncService.Manager.Forms;
using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class DiagnosticsPage : UserControl
{
    private readonly TextBox _output = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Font = ManagerTheme.Mono,
        WordWrap = false,
    };

    private ManagerContext? _context;

    public event EventHandler? RunRequested;

    public DiagnosticsPage()
    {
        Font = ManagerTheme.Body;
        var commands = ManagerTheme.Toolbar();
        var run = ManagerTheme.Command("Run diagnostics");
        run.Click += (_, _) => RunRequested?.Invoke(this, EventArgs.Empty);
        commands.Controls.Add(run);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Diagnostics"), commands, _output);
        Controls.Add(body);
    }

    public void Attach(ManagerContext context)
    {
        _context = context;
        RunRequested += (_, _) => context.RequestRefresh(false);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var context = _context ?? throw new InvalidOperationException("Diagnostics page is not attached.");
        context.Report("Running diagnostics…");
        string text;
        try
        {
            text = (await context.Workspace.LoadDiagnosticsAsync(cancellationToken)).Report;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                _output.Text = ex.Message;
                context.Report(ex.Message, error: true);
            }

            return;
        }

        if (context.IsClosed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        _output.Text = text;
        context.Report("Diagnostics updated.");
    }
}
