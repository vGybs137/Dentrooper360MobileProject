using System.Diagnostics;
using Dentrooper360SyncService.Management.Logging;
using Dentrooper360SyncService.Manager.Forms;
using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class LogsPage : UserControl
{
    private readonly ListBox _files = new() { Dock = DockStyle.Fill };
    private readonly TextBox _content = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Font = ManagerTheme.Mono,
        WordWrap = false,
    };

    private ManagerContext? _context;
    private bool _suppressSelection;
    private int _loadGeneration;

    public event EventHandler? RefreshRequested;
    public event EventHandler? OpenFolderRequested;

    public LogsPage()
    {
        Font = ManagerTheme.Body;
        _files.DisplayMember = nameof(ServiceLogFile.Name);
        _files.SelectedIndexChanged += (_, _) =>
        {
            if (!_suppressSelection)
            {
                _ = LoadSelectedAsync(CancellationToken.None);
            }
        };

        var commands = ManagerTheme.Toolbar();
        commands.Controls.Add(Command("Refresh", () => RefreshRequested));
        commands.Controls.Add(Command("Open folder", () => OpenFolderRequested));

        var split = new RatioSplitContainer(0.28)
        {
            Orientation = Orientation.Vertical,
        };
        split.Panel1.Controls.Add(_files);
        split.Panel2.Controls.Add(_content);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Logs"), commands, split);
        Controls.Add(body);
    }

    public void Attach(ManagerContext context)
    {
        _context = context;
        RefreshRequested += (_, _) => context.RequestRefresh(false);
        OpenFolderRequested += (_, _) => OpenFolder();
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var context = _context ?? throw new InvalidOperationException("Logs page is not attached.");
        context.Report("Loading logs…");
        IReadOnlyList<ServiceLogFile> files;
        var logDirectory = "";
        try
        {
            var listed = await context.Workspace.ListLogsAsync(cancellationToken);
            files = listed.Files;
            logDirectory = listed.DirectoryPath;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                _content.Text = ex.Message;
                context.Report(ex.Message, error: true);
            }

            return;
        }

        if (context.IsClosed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        var selectedPath = (_files.SelectedItem as ServiceLogFile)?.Path;
        _suppressSelection = true;
        try
        {
            _files.Items.Clear();
            foreach (var file in files)
            {
                _files.Items.Add(file);
            }

            var selectedIndex = -1;
            if (selectedPath is not null)
            {
                for (var i = 0; i < _files.Items.Count; i++)
                {
                    if (_files.Items[i] is ServiceLogFile item
                        && string.Equals(item.Path, selectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }

            if (selectedIndex < 0 && _files.Items.Count > 0)
            {
                selectedIndex = 0;
            }

            if (selectedIndex >= 0)
            {
                _files.SelectedIndex = selectedIndex;
            }
        }
        finally
        {
            _suppressSelection = false;
        }

        if (cancellationToken.IsCancellationRequested || context.IsClosed)
        {
            return;
        }

        if (_files.SelectedItem is ServiceLogFile)
        {
            await LoadSelectedAsync(cancellationToken);
            return;
        }

        _content.Text = $"No log files under {logDirectory}.";
        context.Report("No log files.");
    }

    private async Task LoadSelectedAsync(CancellationToken cancellationToken)
    {
        var context = _context;
        if (context is null || _files.SelectedItem is not ServiceLogFile file)
        {
            return;
        }

        var path = file.Path;
        var generation = Interlocked.Increment(ref _loadGeneration);
        string text;
        var failed = false;
        try
        {
            text = (await context.Workspace.ReadLogTailAsync(path, cancellationToken)).Text;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            text = ex.Message;
            failed = true;
        }

        if (context.IsClosed || generation != Volatile.Read(ref _loadGeneration) || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        _content.Text = text;
        _content.SelectionStart = _content.TextLength;
        _content.ScrollToCaret();
        if (failed)
        {
            context.Report(text, error: true);
            return;
        }

        context.Report(text.StartsWith("… (truncated)", StringComparison.Ordinal)
            ? "Showing the end of the log."
            : "Log loaded.");
    }

    private void OpenFolder()
    {
        var context = _context ?? throw new InvalidOperationException("Logs page is not attached.");
        var directory = context.Workspace.EnsureLogDirectory();
        Process.Start(new ProcessStartInfo
        {
            FileName = directory,
            UseShellExecute = true,
        });
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
