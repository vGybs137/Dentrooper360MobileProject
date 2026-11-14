using System.Diagnostics;
using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Management.Logging;
using Dentrooper360SyncService.Management.ServiceControl;
using Dentrooper360SyncService.Manager.Pages;
using Dentrooper360SyncService.Manager.Theming;
using Dentrooper360SyncService.Manager.Workspace;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class MainForm : Form
{
    private readonly ManagerWorkspace _workspace;
    private readonly OverviewPage _overviewPage = new();
    private readonly ServicePage _servicePage = new();
    private readonly TenantsPage _tenantsPage = new();
    private readonly ActivityPage _activityPage = new();
    private readonly LogsPage _logsPage = new();
    private readonly DiagnosticsPage _diagnosticsPage = new();
    private readonly System.Windows.Forms.Timer _autoRefreshTimer = new() { Interval = 5000 };
    private readonly Label _headerState = new() { AutoSize = true, Text = "Checking…", Margin = new Padding(0, 0, 16, 0) };
    private readonly Label _headerMode = new() { AutoSize = true };

    private Label _serviceStateLabel => _servicePage.StateLabel;
    private Label _modeLabel => _servicePage.Mode;
    private NumericUpDown _maxConcurrent => _servicePage.MaxConcurrent;
    private NumericUpDown _syncIntervalSeconds => _servicePage.SyncInterval;
    private TextBox _hostServer => _servicePage.Server;
    private TextBox _hostDatabase => _servicePage.Database;
    private TextBox _hostLogin => _servicePage.Login;
    private TextBox _hostClinicUrl => _servicePage.ClinicUrl;
    private TextBox _hostSqlPassword => _servicePage.SqlPassword;
    private TextBox _hostClinicKey => _servicePage.ClinicKey;
    private Label _hostSecretStatus => _servicePage.Secrets;
    private ListView _tenants => _tenantsPage.Tenants;
    private TextBox _diagnosticsOutput => _diagnosticsPage.Output;
    private Label _statusMessage => _activityPage.StatusMessage;
    private ListView _statusTenants => _activityPage.Tenants;
    private ListView _statusHistory => _activityPage.History;
    private ListBox _logFiles => _logsPage.Files;
    private TextBox _logContent => _logsPage.Content;

    private HostServiceConfig? _host;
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
    private CancellationTokenSource? _refreshCts;
    private Task _refreshTask = Task.CompletedTask;
    private string? _visiblePageName;
    private bool _shown;
    private bool _autoRefresh = true;
    private bool _syncingAutoRefresh;
    private bool _serviceActionInFlight;
    private bool _hostEditorsDirty;
    private bool _bindingHost;
    private bool _suppressLogSelection;
    private int _logLoadGeneration;

    public MainForm(ManagerWorkspace workspace)
    {
        _workspace = workspace;

        Text = "Dentrooper 360 Sync Service Manager";
        Font = ManagerTheme.Body;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 640);
        Size = new Size(1100, 760);
        _statusStrip.Items.Add(_statusLabel);

        var statusRow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = Padding.Empty,
        };
        statusRow.Controls.Add(_headerState);
        statusRow.Controls.Add(_headerMode);
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = SystemColors.ControlLight,
            Padding = new Padding(ManagerTheme.PagePadding, 12, ManagerTheme.PagePadding, 12),
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        header.Controls.Add(new Label
        {
            Text = "Dentrooper 360 Sync Service",
            Font = ManagerTheme.Header,
            AutoSize = true,
            Margin = Padding.Empty,
        }, 0, 0);
        header.Controls.Add(statusRow, 0, 1);

        _tabs.TabPages.Add(Page("overview", "Overview", _overviewPage));
        _tabs.TabPages.Add(Page("service", "Service", _servicePage));
        _tabs.TabPages.Add(Page("tenants", "Tenants", _tenantsPage));
        _tabs.TabPages.Add(Page("activity", "Activity", _activityPage));
        _tabs.TabPages.Add(Page("logs", "Logs", _logsPage));
        _tabs.TabPages.Add(Page("diagnostics", "Diagnostics", _diagnosticsPage));
        Controls.Add(_tabs);
        Controls.Add(header);
        Controls.Add(_statusStrip);
        WirePageActions();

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
        WatchHostEditors();
    }

    private static TabPage Page(string name, string title, Control content)
    {
        var page = new TabPage(title) { Name = name };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        return page;
    }

    private void WirePageActions()
    {
        _overviewPage.RefreshRequested += (_, _) => _ = BeginRefreshVisiblePage();
        _overviewPage.StartRequested += (_, _) => _ = RunServiceActionAsync(ServiceControlCommand.Start);
        _overviewPage.StopRequested += (_, _) => _ = RunServiceActionAsync(ServiceControlCommand.Stop);
        _overviewPage.RestartRequested += (_, _) => _ = RunServiceActionAsync(ServiceControlCommand.Restart);
        _overviewPage.AutoRefresh.CheckedChanged += (_, _) => SyncAutoRefresh(_overviewPage.AutoRefresh.Checked);

        _servicePage.RefreshRequested += (_, _) => _ = BeginRefreshVisiblePage();
        _servicePage.StartRequested += (_, _) => _ = RunServiceActionAsync(ServiceControlCommand.Start);
        _servicePage.StopRequested += (_, _) => _ = RunServiceActionAsync(ServiceControlCommand.Stop);
        _servicePage.RestartRequested += (_, _) => _ = RunServiceActionAsync(ServiceControlCommand.Restart);
        _servicePage.SaveRequested += (_, _) => _ = SaveHostAsync();

        _tenantsPage.RefreshRequested += (_, _) => _ = BeginRefreshVisiblePage();
        _tenantsPage.AddRequested += (_, _) => AddTenant();
        _tenantsPage.EditRequested += (_, _) => EditTenant();
        _tenantsPage.ToggleRequested += (_, _) => _ = ToggleTenantAsync();
        _tenantsPage.RemoveRequested += (_, _) => _ = RemoveTenantAsync();
        _tenantsPage.SyncRequested += (_, _) => _ = TriggerConfiguredTenantSyncAsync();

        _activityPage.RefreshRequested += (_, _) => _ = BeginRefreshVisiblePage();
        _activityPage.SyncRequested += (_, _) => _ = TriggerSelectedSyncAsync();
        _activityPage.AutoRefresh.CheckedChanged += (_, _) => SyncAutoRefresh(_activityPage.AutoRefresh.Checked);

        _logsPage.RefreshRequested += (_, _) => _ = BeginRefreshVisiblePage();
        _logsPage.OpenFolderRequested += (_, _) => OpenLogFolder();
        _logsPage.SelectionChanged += (_, _) =>
        {
            if (!_suppressLogSelection)
            {
                _ = LoadSelectedLogAsync(CancellationToken.None);
            }
        };
        _diagnosticsPage.RunRequested += (_, _) => _ = BeginRefreshVisiblePage();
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

    private void WatchHostEditors()
    {
        void MarkDirty(object? sender, EventArgs e)
        {
            if (_shown && !_bindingHost)
            {
                _hostEditorsDirty = true;
            }
        }

        _hostServer.TextChanged += MarkDirty;
        _hostDatabase.TextChanged += MarkDirty;
        _hostLogin.TextChanged += MarkDirty;
        _hostClinicUrl.TextChanged += MarkDirty;
        _hostSqlPassword.TextChanged += MarkDirty;
        _hostClinicKey.TextChanged += MarkDirty;
        _maxConcurrent.ValueChanged += MarkDirty;
        _syncIntervalSeconds.ValueChanged += MarkDirty;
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
                    await RefreshOverviewAsync(cts.Token);
                    break;
                case "service":
                    await RefreshServicePageAsync(cts.Token, preserveHostEdits);
                    break;
                case "tenants":
                    await RefreshTenantsPageAsync(cts.Token);
                    break;
                case "activity":
                    await RefreshStatusAsync(cts.Token);
                    break;
                case "logs":
                    await RefreshLogsAsync(cts.Token);
                    break;
                case "diagnostics":
                    await RefreshDiagnosticsAsync(cts.Token);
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

    private async Task RefreshLogsAsync(CancellationToken cancellationToken)
    {
        Report("Loading logs…");
        IReadOnlyList<ServiceLogFile> files;
        var logDirectory = "";
        try
        {
            var listed = await _workspace.ListLogsAsync(cancellationToken);
            files = listed.Files;
            logDirectory = listed.DirectoryPath;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _logContent.Text = ex.Message;
                Report(ex.Message, error: true);
            }

            return;
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        var selectedPath = (_logFiles.SelectedItem as ServiceLogFile)?.Path;
        _suppressLogSelection = true;
        try
        {
            _logFiles.Items.Clear();
            foreach (var file in files)
            {
                _logFiles.Items.Add(file);
            }

            var selectedIndex = -1;
            if (selectedPath is not null)
            {
                for (var i = 0; i < _logFiles.Items.Count; i++)
                {
                    if (_logFiles.Items[i] is ServiceLogFile item
                        && string.Equals(item.Path, selectedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }

            if (selectedIndex < 0 && _logFiles.Items.Count > 0)
            {
                selectedIndex = 0;
            }

            if (selectedIndex >= 0)
            {
                _logFiles.SelectedIndex = selectedIndex;
            }
        }
        finally
        {
            _suppressLogSelection = false;
        }

        if (cancellationToken.IsCancellationRequested || IsDisposed)
        {
            return;
        }

        if (_logFiles.SelectedItem is ServiceLogFile)
        {
            await LoadSelectedLogAsync(cancellationToken);
            return;
        }

        _logContent.Text = $"No log files under {logDirectory}.";
        Report("No log files.");
    }

    private async Task LoadSelectedLogAsync(CancellationToken cancellationToken)
    {
        if (_logFiles.SelectedItem is not ServiceLogFile file)
        {
            return;
        }

        var path = file.Path;
        var generation = Interlocked.Increment(ref _logLoadGeneration);
        string text;
        var failed = false;
        try
        {
            text = (await _workspace.ReadLogTailAsync(path, cancellationToken)).Text;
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

        if (IsDisposed || generation != Volatile.Read(ref _logLoadGeneration) || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        _logContent.Text = text;
        _logContent.SelectionStart = _logContent.TextLength;
        _logContent.ScrollToCaret();
        if (failed)
        {
            Report(text, error: true);
            return;
        }

        Report(text.StartsWith("… (truncated)", StringComparison.Ordinal)
            ? "Showing the end of the log."
            : "Log loaded.");
    }

    private void OpenLogFolder()
    {
        var directory = _workspace.EnsureLogDirectory();
        Process.Start(new ProcessStartInfo
        {
            FileName = directory,
            UseShellExecute = true,
        });
    }

    private async Task RefreshStatusAsync(CancellationToken cancellationToken = default)
    {
        Report("Loading status…");
        try
        {
            var snapshot = (await _workspace.LoadActivityAsync(cancellationToken)).Status;
            if (IsDisposed || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            RenderStatus(snapshot);
            var updated = $"Updated {snapshot.CapturedAt.LocalDateTime:G}";
            _statusMessage.Text = updated;
            _statusMessage.ForeColor = SystemColors.ControlText;
            Report(updated);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (IsDisposed || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            _statusMessage.Text = ex.Message;
            _statusMessage.ForeColor = Color.Firebrick;
            _statusTenants.Items.Clear();
            _statusHistory.Items.Clear();
            Report(ex.Message, error: true);
        }
    }

    private void RenderStatus(SyncStatusSnapshot snapshot)
    {
        _statusTenants.BeginUpdate();
        _statusHistory.BeginUpdate();
        try
        {
            _statusTenants.Items.Clear();
            foreach (var tenant in snapshot.Tenants)
            {
                var item = new ListViewItem(tenant.CustomerId);
                item.SubItems.Add(tenant.InFlight ? "Yes" : "No");
                item.SubItems.Add(tenant.LastEligibilityCanSync switch
                {
                    true => "Valid",
                    false => "Denied",
                    null => "Unknown",
                });
                item.SubItems.Add(tenant.LastEligibilityReason ?? "");
                item.SubItems.Add(tenant.LastResult?.Status.ToString() ?? "");
                item.SubItems.Add(tenant.LastResult?.ErrorMessage ?? "");
                item.Tag = tenant.CustomerId;
                _statusTenants.Items.Add(item);
            }

            _statusHistory.Items.Clear();
            foreach (var entry in snapshot.History)
            {
                var item = new ListViewItem(entry.CompletedAt.LocalDateTime.ToString("G"));
                item.SubItems.Add(entry.CustomerId);
                item.SubItems.Add(entry.Status.ToString());
                item.SubItems.Add(entry.CreatedCount.ToString());
                item.SubItems.Add(entry.UpdatedCount.ToString());
                item.SubItems.Add(entry.FailedCount.ToString());
                item.SubItems.Add(entry.ErrorMessage ?? "");
                _statusHistory.Items.Add(item);
            }
        }
        finally
        {
            _statusTenants.EndUpdate();
            _statusHistory.EndUpdate();
        }
    }

    private async Task TriggerSelectedSyncAsync()
    {
        if (_statusTenants.SelectedItems.Count == 0)
        {
            MessageBox.Show(this, "Select a tenant status row first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var customerId = _statusTenants.SelectedItems[0].Tag as string
            ?? _statusTenants.SelectedItems[0].Text;
        await TriggerSyncCoreAsync(customerId);
    }

    private async Task TriggerConfiguredTenantSyncAsync()
    {
        var selected = SelectedTenant();
        if (selected is null)
        {
            return;
        }

        await TriggerSyncCoreAsync(selected.Index.CustomerId);
    }

    private async Task TriggerSyncCoreAsync(string customerId)
    {
        try
        {
            var message = await _workspace.TriggerSyncAsync(customerId);
            _statusMessage.Text = message;
            _statusMessage.ForeColor = SystemColors.ControlText;
            Report(message);
            await Task.Delay(500);
            await RefreshStatusAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task RefreshOverviewAsync(CancellationToken cancellationToken)
    {
        Report("Loading overview…");
        SyncServiceStatus status;
        try
        {
            status = (await _workspace.GetServiceStatusAsync(cancellationToken)).Status;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                ShowServiceUnavailable(ex.Message);
                Report(ex.Message, error: true);
            }

            return;
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        BindServiceStatus(status);

        HostServiceConfig? host = null;
        var hostLoaded = false;
        try
        {
            host = (await _workspace.LoadHostAsync(cancellationToken)).Host;
            hostLoaded = true;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _overviewPage.ModeValue.Text = "(error)";
                Report(ex.Message, error: true);
            }
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (hostLoaded)
        {
            if (_hostEditorsDirty && _host is not null)
            {
                ApplyHostSummary(host);
            }
            else
            {
                BindHost(host);
            }
        }

        try
        {
            var tenants = (await _workspace.LoadTenantsAsync(cancellationToken)).Tenants;
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                var enabled = 0;
                foreach (var tenant in tenants)
                {
                    if (tenant.Index.Enabled)
                    {
                        enabled++;
                    }
                }

                _overviewPage.TenantsValue.Text = $"{enabled} enabled / {tenants.Count} total";
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _overviewPage.TenantsValue.Text = "(error)";
                Report(ex.Message, error: true);
            }
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var activity = await _workspace.LoadActivityAsync(cancellationToken);
            if (IsDisposed || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            ApplyActivitySummary(activity.Status);
            Report($"Service: {status.State}");
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _overviewPage.LastSyncValue.Text = "Unavailable";
                _overviewPage.LastErrorValue.Text = ex.Message;
                _overviewPage.LastErrorValue.ForeColor = ManagerTheme.Error;
                Report(ex.Message, error: true);
            }
        }
    }

    private async Task RefreshServicePageAsync(CancellationToken cancellationToken, bool preserveHostEdits = false)
    {
        Report("Loading service…");
        SyncServiceStatus status;
        try
        {
            status = (await _workspace.GetServiceStatusAsync(cancellationToken)).Status;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                ShowServiceUnavailable(ex.Message);
                Report(ex.Message, error: true);
            }

            return;
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        BindServiceStatus(status);
        if (preserveHostEdits && _hostEditorsDirty && _host is not null)
        {
            Report($"Service: {status.State}");
            return;
        }

        HostServiceConfig? host;
        try
        {
            host = (await _workspace.LoadHostAsync(cancellationToken)).Host;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _modeLabel.Text = "(error)";
                Report(ex.Message, error: true);
            }

            return;
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        BindHost(host);
        Report($"Service: {status.State}");
    }

    private void BindServiceStatus(SyncServiceStatus status)
    {
        _serviceStateLabel.Text = $"Service: {status.State}" +
            (string.IsNullOrWhiteSpace(status.DisplayName) ? "" : $" ({status.DisplayName})");
        _headerState.Text = status.State.ToString();
        _overviewPage.StateValue.Text = status.State.ToString();
        var color = status.State switch
        {
            SyncServiceState.Running => ManagerTheme.Running,
            SyncServiceState.NotInstalled or SyncServiceState.Unknown => ManagerTheme.Error,
            _ => SystemColors.ControlText,
        };
        _headerState.ForeColor = color;
        _overviewPage.StateValue.ForeColor = color;
    }

    private void ShowServiceUnavailable(string message)
    {
        _serviceStateLabel.Text = $"Service: error — {message}";
        _headerState.Text = "Unavailable";
        _overviewPage.StateValue.Text = "Unavailable";
        _headerState.ForeColor = ManagerTheme.Error;
        _overviewPage.StateValue.ForeColor = ManagerTheme.Error;
    }

    private void ApplyHostSummary(HostServiceConfig? host)
    {
        if (host is null)
        {
            _headerMode.Text = "Not installed";
            _overviewPage.ModeValue.Text = "(not installed)";
            _overviewPage.IntervalValue.Text = "—";
            return;
        }

        _headerMode.Text = host.DeploymentMode.ToString();
        _overviewPage.ModeValue.Text = host.DeploymentMode.ToString();
        var seconds = host.SyncIntervalSeconds ?? 0;
        _overviewPage.IntervalValue.Text = seconds > 0 ? $"{seconds} seconds" : "Not set";
    }

    private void ApplyActivitySummary(SyncStatusSnapshot snapshot)
    {
        var last = snapshot.History.Count == 0 ? null : snapshot.History[0];
        if (last is null)
        {
            _overviewPage.LastSyncValue.Text = "No synchronizations yet";
            _overviewPage.LastSyncValue.ForeColor = SystemColors.ControlText;
        }
        else
        {
            _overviewPage.LastSyncValue.Text =
                $"{last.CompletedAt.LocalDateTime:g} — {last.CustomerId} — {last.Status}";
            _overviewPage.LastSyncValue.ForeColor = last.Status == SyncRunStatus.Failed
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
            _overviewPage.LastErrorValue.Text = "None";
            _overviewPage.LastErrorValue.ForeColor = SystemColors.ControlText;
        }
        else
        {
            _overviewPage.LastErrorValue.Text =
                $"{error.CompletedAt.LocalDateTime:g} — {error.CustomerId} — {error.ErrorMessage}";
            _overviewPage.LastErrorValue.ForeColor = ManagerTheme.Error;
        }
    }

    private void BindHost(HostServiceConfig? host)
    {
        _bindingHost = true;
        try
        {
            _host = host;
            ApplyHostSummary(_host);
            if (_host is null)
            {
                _modeLabel.Text = "(not installed / missing config)";
                _maxConcurrent.Value = 0;
                _syncIntervalSeconds.Value = 0;
                _hostServer.Text = "";
                _hostDatabase.Text = "";
                _hostLogin.Text = "";
                _hostClinicUrl.Text = "";
                _hostSqlPassword.Text = "";
                _hostClinicKey.Text = "";
                _hostSecretStatus.Text = "n/a";
                return;
            }

            _modeLabel.Text = _host.DeploymentMode.ToString();
            _maxConcurrent.Value = _host.MaxConcurrentTenants ?? 0;
            _syncIntervalSeconds.Value = _host.SyncIntervalSeconds ?? 0;
            _hostServer.Text = _host.Server;
            _hostDatabase.Text = _host.Database;
            _hostLogin.Text = _host.RuntimeSqlLogin;
            _hostClinicUrl.Text = _host.ClinicApiUrl ?? "";
            _hostSqlPassword.Text = "";
            _hostClinicKey.Text = "";
            _hostSecretStatus.Text =
                $"SQL={(_host.RuntimeSqlSecretPresent ? "yes" : "no")}; API={(_host.ClinicApiSecretPresent ? "yes" : "no")}";

            var onPrem = _host.DeploymentMode == HostDeploymentMode.OnPremise;
            _hostServer.Enabled = onPrem;
            _hostDatabase.Enabled = onPrem;
            _hostLogin.Enabled = onPrem;
        }
        finally
        {
            _bindingHost = false;
            _hostEditorsDirty = false;
        }
    }

    private async Task RefreshTenantsPageAsync(CancellationToken cancellationToken)
    {
        Report("Loading tenants…");
        IReadOnlyList<ManagedTenant> tenants;
        try
        {
            tenants = (await _workspace.LoadTenantsAsync(cancellationToken)).Tenants;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _tenants.Items.Clear();
                Report(ex.Message, error: true);
            }

            return;
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        BindTenants(tenants);
        Report(tenants.Count == 0 ? "No tenants registered." : $"{tenants.Count} tenant(s).");
    }

    private void BindTenants(IReadOnlyList<ManagedTenant> tenants)
    {
        _tenants.BeginUpdate();
        try
        {
            _tenants.Items.Clear();
            foreach (var tenant in tenants)
            {
                var item = new ListViewItem(tenant.Index.CustomerId);
                item.SubItems.Add(tenant.Index.Enabled ? "Yes" : "No");
                item.SubItems.Add(tenant.Index.ProductId ?? tenant.Config.ProductId ?? "");
                item.SubItems.Add(tenant.Config.Server);
                item.SubItems.Add(tenant.Config.Database);
                item.SubItems.Add(
                    $"SQL={(tenant.RuntimeSqlSecretPresent ? "yes" : "no")}; API={(tenant.ClinicApiSecretPresent ? "yes" : "no")}");
                item.Tag = tenant;
                _tenants.Items.Add(item);
            }
        }
        finally
        {
            _tenants.EndUpdate();
        }

        _tenantsPage.ShowEmpty(tenants.Count == 0);
    }

    private async Task RefreshDiagnosticsAsync(CancellationToken cancellationToken)
    {
        Report("Running diagnostics…");
        string text;
        try
        {
            text = (await _workspace.LoadDiagnosticsAsync(cancellationToken)).Report;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _diagnosticsOutput.Text = ex.Message;
                Report(ex.Message, error: true);
            }

            return;
        }

        if (IsDisposed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        _diagnosticsOutput.Text = text;
        Report("Diagnostics updated.");
    }

    private async Task SaveHostAsync()
    {
        if (_host is null)
        {
            MessageBox.Show(this, "No service-config.json found to update.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var sqlPassword = string.IsNullOrWhiteSpace(_hostSqlPassword.Text) ? null : _hostSqlPassword.Text;
            var clinicKey = string.IsNullOrWhiteSpace(_hostClinicKey.Text) ? null : _hostClinicKey.Text;
            var updated = new HostServiceConfig
            {
                DeploymentMode = _host.DeploymentMode,
                Server = _hostServer.Text.Trim(),
                Database = _hostDatabase.Text.Trim(),
                RuntimeSqlLogin = _hostLogin.Text.Trim(),
                ProvisioningSchemaVersion = _host.ProvisioningSchemaVersion,
                ClinicApiUrl = string.IsNullOrWhiteSpace(_hostClinicUrl.Text) ? null : _hostClinicUrl.Text.Trim(),
                ClinicCustomerId = _host.ClinicCustomerId,
                MaxConcurrentTenants = _maxConcurrent.Value <= 0 ? null : (int)_maxConcurrent.Value,
                SyncIntervalSeconds = _syncIntervalSeconds.Value <= 0 ? null : (int)_syncIntervalSeconds.Value,
                RuntimeSqlSecretPresent = _host.RuntimeSqlSecretPresent,
                ClinicApiSecretPresent = _host.ClinicApiSecretPresent,
            };
            var cachesStale = sqlPassword is not null
                || clinicKey is not null
                || !string.Equals(_host.Server, updated.Server, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(_host.Database, updated.Database, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(_host.RuntimeSqlLogin, updated.RuntimeSqlLogin, StringComparison.Ordinal)
                || !string.Equals(_host.ClinicApiUrl ?? "", updated.ClinicApiUrl ?? "", StringComparison.OrdinalIgnoreCase);

            await CancelRefreshAsync();
            var saved = await _workspace.SaveHostAsync(updated, sqlPassword, clinicKey, cachesStale);
            await RefreshServicePageAsync(CancellationToken.None);
            MessageBox.Show(this, string.Join(Environment.NewLine, saved.Notes), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddTenant() => _ = UpsertTenantAsync(existing: null);

    private void EditTenant()
    {
        var selected = SelectedTenant();
        if (selected is null)
        {
            return;
        }

        _ = UpsertTenantAsync(selected);
    }

    private async Task UpsertTenantAsync(ManagedTenant? existing)
    {
        using var dialog = new TenantEditForm(existing);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var request = dialog.ToRequest();
            var invalidateCaches = ManagerWorkspace.RequiresCacheInvalidation(existing, request);
            await CancelRefreshAsync();
            var saved = await _workspace.UpsertTenantAsync(request);
            if (invalidateCaches)
            {
                try
                {
                    await _workspace.InvalidateCachesAsync(saved.Index.CustomerId);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        this,
                        "Tenant saved, but cache invalidation failed: " + ex.Message,
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }

            await RefreshTenantsPageAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ToggleTenantAsync()
    {
        var selected = SelectedTenant();
        if (selected is null)
        {
            return;
        }

        var customerId = selected.Index.CustomerId;
        var enabled = !selected.Index.Enabled;
        try
        {
            await CancelRefreshAsync();
            await _workspace.SetTenantEnabledAsync(customerId, enabled);
            await RefreshTenantsPageAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task RemoveTenantAsync()
    {
        var selected = SelectedTenant();
        if (selected is null)
        {
            return;
        }

        var customerId = selected.Index.CustomerId;
        var confirm = MessageBox.Show(
            this,
            $"Remove tenant {customerId} and delete its folder?",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await CancelRefreshAsync();
            await _workspace.RemoveTenantAsync(customerId);
            await RefreshTenantsPageAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private ManagedTenant? SelectedTenant()
    {
        if (_tenants.SelectedItems.Count == 0)
        {
            MessageBox.Show(this, "Select a tenant first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        return _tenants.SelectedItems[0].Tag as ManagedTenant;
    }

    private async Task RunServiceActionAsync(ServiceControlCommand command)
    {
        if (_serviceActionInFlight)
        {
            return;
        }

        if (command is ServiceControlCommand.Stop or ServiceControlCommand.Restart)
        {
            var verb = command == ServiceControlCommand.Stop ? "Stop" : "Restart";
            var confirm = MessageBox.Show(
                this,
                $"{verb} the Windows service {SyncServicePaths.WindowsServiceName}?",
                Text,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (confirm != DialogResult.Yes)
            {
                return;
            }
        }

        _serviceActionInFlight = true;
        SetServiceCommandButtonsEnabled(false);
        Report("Waiting for the service…");
        try
        {
            var status = (await _workspace.ControlServiceAsync(command, TimeSpan.FromSeconds(30))).Status;
            if (IsDisposed)
            {
                return;
            }

            BindServiceStatus(status);
            Report($"Service: {status.State}");
        }
        catch (Exception ex)
        {
            if (IsDisposed)
            {
                return;
            }

            Report(ex.Message, error: true);
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            try
            {
                var status = (await _workspace.GetServiceStatusAsync()).Status;
                if (!IsDisposed)
                {
                    BindServiceStatus(status);
                }
            }
            catch (Exception refreshEx)
            {
                if (!IsDisposed)
                {
                    ShowServiceUnavailable(refreshEx.Message);
                }
            }
        }
        finally
        {
            _serviceActionInFlight = false;
            if (!IsDisposed)
            {
                SetServiceCommandButtonsEnabled(true);
            }
        }
    }

    private void SetServiceCommandButtonsEnabled(bool enabled)
    {
        _overviewPage.SetCommandsEnabled(enabled);
        _servicePage.SetCommandsEnabled(enabled);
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
