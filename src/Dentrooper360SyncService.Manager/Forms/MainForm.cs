using Dentrooper360SyncService.Manager.Pages;
using Dentrooper360SyncService.Manager.Theming;
using Dentrooper360SyncService.Manager.Workspace;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class MainForm : Form
{
    private readonly OverviewPage _overviewPage = new();
    private readonly ServicePage _servicePage = new();
    private readonly TenantsPage _tenantsPage = new();
    private readonly ActivityPage _activityPage = new();
    private readonly LogsPage _logsPage = new();
    private readonly DiagnosticsPage _diagnosticsPage = new();
    private readonly System.Windows.Forms.Timer _autoRefreshTimer = new() { Interval = 5000 };
    private readonly ManagerHeader _header = new();
    private readonly StatusStrip _statusStrip = new()
    {
        Dock = DockStyle.Bottom,
        SizingGrip = false,
    };
    private readonly ToolStripStatusLabel _statusLabel = new()
    {
        Spring = true,
        TextAlign = ContentAlignment.MiddleLeft,
    };
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly ManagerContext _context;

    private CancellationTokenSource? _refreshCts;
    private Task _refreshTask = Task.CompletedTask;
    private string? _visiblePageName;
    private bool _shown;
    private bool _autoRefresh = true;
    private bool _syncingAutoRefresh;

    public MainForm(ManagerWorkspace workspace)
    {
        _context = new ManagerContext(workspace, this, Report, CancelRefreshAsync);
        _context.RequestRefresh = preserveHostEdits => _ = BeginRefreshVisiblePage(preserveHostEdits);
        var serviceStatus = new ServiceStatusPresenter(_header, _overviewPage, _servicePage);
        var hostSummary = new HostSummaryPresenter(_header, _overviewPage);
        var commands = new ServiceCommandController(_context, serviceStatus, _overviewPage, _servicePage);
        _overviewPage.Attach(_context, _servicePage, serviceStatus, hostSummary, commands);
        _servicePage.Attach(_context, serviceStatus, hostSummary, commands);
        _tenantsPage.Attach(_context, _activityPage);
        _activityPage.Attach(_context);
        _logsPage.Attach(_context);
        _diagnosticsPage.Attach(_context);

        Text = "Dentrooper 360 Sync Service Manager";
        Font = ManagerTheme.Body;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 640);
        Size = new Size(1100, 760);
        _statusStrip.Items.Add(_statusLabel);

        _tabs.TabPages.Add(Page("overview", "Overview", _overviewPage));
        _tabs.TabPages.Add(Page("service", "Service", _servicePage));
        _tabs.TabPages.Add(Page("tenants", "Tenants", _tenantsPage));
        _tabs.TabPages.Add(Page("activity", "Activity", _activityPage));
        _tabs.TabPages.Add(Page("logs", "Logs", _logsPage));
        _tabs.TabPages.Add(Page("diagnostics", "Diagnostics", _diagnosticsPage));
        Controls.Add(_tabs);
        Controls.Add(_header);
        Controls.Add(_statusStrip);

        _overviewPage.AutoRefresh.CheckedChanged += (_, _) => SyncAutoRefresh(_overviewPage.AutoRefresh.Checked);
        _activityPage.AutoRefresh.CheckedChanged += (_, _) => SyncAutoRefresh(_activityPage.AutoRefresh.Checked);
        _tabs.SelectedIndexChanged += (_, _) =>
        {
            if (_shown && _tabs.SelectedTab?.Name != _visiblePageName)
            {
                _ = BeginRefreshVisiblePage(preserveHostEdits: true);
            }
        };
        Shown += (_, _) =>
        {
            _shown = true;
            _servicePage.BeginTrackingEdits();
            _autoRefreshTimer.Start();
            _ = BeginRefreshVisiblePage();
        };
        FormClosed += (_, _) =>
        {
            _autoRefreshTimer.Stop();
            _autoRefreshTimer.Dispose();
            _refreshCts?.Cancel();
        };
        _autoRefreshTimer.Tick += (_, _) =>
        {
            if (!_autoRefresh || !_shown || WindowState == FormWindowState.Minimized)
            {
                return;
            }

            var page = _tabs.SelectedTab?.Name;
            if (page is "overview" or "activity")
            {
                _ = BeginRefreshVisiblePage(preserveHostEdits: true);
            }
        };
    }

    private static TabPage Page(string name, string title, Control content)
    {
        var page = new TabPage(title) { Name = name };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        return page;
    }

    private void SyncAutoRefresh(bool enabled)
    {
        if (_syncingAutoRefresh)
        {
            return;
        }

        _syncingAutoRefresh = true;
        _autoRefresh = enabled;
        _overviewPage.AutoRefresh.Checked = enabled;
        _activityPage.AutoRefresh.Checked = enabled;
        _syncingAutoRefresh = false;
    }

    private Task BeginRefreshVisiblePage(bool preserveHostEdits = false)
    {
        if (IsDisposed)
        {
            return Task.CompletedTask;
        }

        var previous = _refreshCts;
        var next = new CancellationTokenSource();
        _refreshCts = next;
        previous?.Cancel();

        var page = _tabs.SelectedTab?.Name;
        _visiblePageName = page;
        var task = RefreshVisiblePageAsync(page, next, preserveHostEdits);
        _refreshTask = task;
        return task;
    }

    private async Task CancelRefreshAsync()
    {
        _refreshCts?.Cancel();
        try
        {
            await _refreshTask;
        }
        catch (Exception)
        {
        }
    }

    private async Task RefreshVisiblePageAsync(string? page, CancellationTokenSource cts, bool preserveHostEdits)
    {
        try
        {
            switch (page)
            {
                case "overview":
                    await _overviewPage.RefreshAsync(cts.Token);
                    break;
                case "service":
                    await _servicePage.RefreshAsync(cts.Token, preserveHostEdits);
                    break;
                case "tenants":
                    await _tenantsPage.RefreshAsync(cts.Token);
                    break;
                case "activity":
                    await _activityPage.RefreshAsync(cts.Token);
                    break;
                case "logs":
                    await _logsPage.RefreshAsync(cts.Token);
                    break;
                case "diagnostics":
                    await _diagnosticsPage.RefreshAsync(cts.Token);
                    break;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException) when (IsDisposed)
        {
        }
        catch (Exception ex) when (!IsDisposed)
        {
            if (!cts.IsCancellationRequested)
            {
                Report(ex.Message, error: true);
            }
        }
        finally
        {
            if (!ReferenceEquals(_refreshCts, cts) || IsDisposed)
            {
                cts.Dispose();
            }
        }
    }

    private void Report(string message, bool error = false)
    {
        if (IsDisposed)
        {
            return;
        }

        _statusLabel.Text = message;
        _statusLabel.ForeColor = error ? ManagerTheme.Error : SystemColors.ControlText;
    }
}
