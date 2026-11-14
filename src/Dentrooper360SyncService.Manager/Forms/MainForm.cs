using System.Diagnostics;
using Dentrooper360SyncService.Management.Configuration.Host;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Management.Diagnostics;
using Dentrooper360SyncService.Management.Ipc;
using Dentrooper360SyncService.Management.Logging;
using Dentrooper360SyncService.Management.ServiceControl;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class MainForm : Form
{
    private readonly string _rootDirectory = SyncServicePaths.DefaultRootDirectory;
    private readonly HostServiceConfigStore _hostStore;
    private readonly TenantRegistryStore _tenantStore;
    private readonly SyncWindowsService _windowsService;
    private readonly InstallationDiagnostics _diagnostics;
    private readonly ManagementIpcClient _ipc = new();

    private readonly Label _serviceStateLabel = new() { AutoSize = true };
    private readonly Label _modeLabel = new() { AutoSize = true };
    private readonly NumericUpDown _maxConcurrent = new() { Minimum = 0, Maximum = 128, Width = 80 };
    private readonly NumericUpDown _syncIntervalSeconds = new() { Minimum = 0, Maximum = 86400, Width = 80 };
    private readonly TextBox _hostServer = new() { Width = 280 };
    private readonly TextBox _hostDatabase = new() { Width = 280 };
    private readonly TextBox _hostLogin = new() { Width = 280 };
    private readonly TextBox _hostClinicUrl = new() { Width = 280 };
    private readonly TextBox _hostSqlPassword = new() { Width = 280, UseSystemPasswordChar = true };
    private readonly TextBox _hostClinicKey = new() { Width = 280, UseSystemPasswordChar = true };
    private readonly Label _hostSecretStatus = new() { AutoSize = true };
    private readonly ListView _tenants = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        View = View.Details,
    };
    private readonly TextBox _diagnosticsOutput = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Font = new Font(FontFamily.GenericMonospace, 9f),
    };
    private readonly Label _statusMessage = new() { AutoSize = true };
    private readonly ListView _statusTenants = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        View = View.Details,
    };
    private readonly ListView _statusHistory = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        View = View.Details,
    };
    private readonly ListBox _logFiles = new() { Dock = DockStyle.Fill };
    private readonly TextBox _logContent = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Font = new Font(FontFamily.GenericMonospace, 9f),
        WordWrap = false,
    };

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
    private readonly SemaphoreSlim _storeGate = new(1, 1);
    private Button? _startButton;
    private Button? _stopButton;
    private Button? _restartButton;
    private CancellationTokenSource? _refreshCts;
    private Task _refreshTask = Task.CompletedTask;
    private int _visibleRefreshPage = -1;
    private bool _shown;
    private bool _serviceActionInFlight;
    private bool _hostEditorsDirty;
    private bool _bindingHost;
    private bool _suppressLogSelection;
    private int _logLoadGeneration;

    public MainForm()
    {
        _hostStore = new HostServiceConfigStore(_rootDirectory);
        _tenantStore = new TenantRegistryStore(_rootDirectory);
        _windowsService = new SyncWindowsService();
        _diagnostics = new InstallationDiagnostics(_rootDirectory);

        Text = "Dentrooper 360 Sync Service Manager";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 640);
        Size = new Size(1000, 720);
        _logFiles.DisplayMember = nameof(ServiceLogFile.Name);
        _statusStrip.Items.Add(_statusLabel);

        _tabs.TabPages.Add(BuildServicePage());
        _tabs.TabPages.Add(BuildTenantsPage());
        _tabs.TabPages.Add(BuildStatusPage());
        _tabs.TabPages.Add(BuildLogsPage());
        _tabs.TabPages.Add(BuildDiagnosticsPage());
        Controls.Add(_tabs);
        Controls.Add(_statusStrip);

        _tabs.SelectedIndexChanged += (_, _) =>
        {
            if (_shown && _tabs.SelectedIndex != _visibleRefreshPage)
            {
                _ = BeginRefreshVisiblePage(preserveHostEdits: true);
            }
        };
        Shown += (_, _) =>
        {
            _shown = true;
            _ = BeginRefreshVisiblePage();
        };
        FormClosed += (_, _) => _refreshCts?.Cancel();
        WatchHostEditors();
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

    private TabPage BuildServicePage()
    {
        var page = new TabPage("Service");
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var servicePanel = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        _startButton = Button("Start", () => _ = RunServiceActionAsync(_windowsService.Start));
        _stopButton = Button("Stop", () => _ = RunServiceActionAsync(_windowsService.Stop));
        _restartButton = Button("Restart", () => _ = RunServiceActionAsync(_windowsService.Restart));
        servicePanel.Controls.Add(_serviceStateLabel);
        servicePanel.Controls.Add(Button("Refresh", () => _ = BeginRefreshVisiblePage()));
        servicePanel.Controls.Add(_startButton);
        servicePanel.Controls.Add(_stopButton);
        servicePanel.Controls.Add(_restartButton);

        var hostPanel = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(0, 12, 0, 0) };
        hostPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        hostPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        AddLabeled(hostPanel, "Deployment mode", _modeLabel);
        AddLabeled(hostPanel, "Max concurrent", _maxConcurrent);
        AddLabeled(hostPanel, "Sync interval (sec)", _syncIntervalSeconds);
        AddLabeled(hostPanel, "SQL Server", _hostServer);
        AddLabeled(hostPanel, "Database", _hostDatabase);
        AddLabeled(hostPanel, "Runtime SQL login", _hostLogin);
        AddLabeled(hostPanel, "Clinic API URL", _hostClinicUrl);
        AddLabeled(hostPanel, "SQL password", _hostSqlPassword);
        AddLabeled(hostPanel, "Clinic API key", _hostClinicKey);
        AddLabeled(hostPanel, "Secrets", _hostSecretStatus);

        var saveHost = Button("Save host settings", () => _ = SaveHostAsync());
        root.Controls.Add(servicePanel);
        root.Controls.Add(hostPanel);
        root.Controls.Add(saveHost);
        page.Controls.Add(root);
        return page;
    }

    private TabPage BuildTenantsPage()
    {
        var page = new TabPage("Tenants");
        _tenants.Columns.Add("Customer ID", 260);
        _tenants.Columns.Add("Enabled", 70);
        _tenants.Columns.Add("Product", 120);
        _tenants.Columns.Add("Server", 140);
        _tenants.Columns.Add("Database", 140);
        _tenants.Columns.Add("Secrets", 100);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(Button("Refresh", () => _ = BeginRefreshVisiblePage()));
        buttons.Controls.Add(Button("Add", AddTenant));
        buttons.Controls.Add(Button("Edit", EditTenant));
        buttons.Controls.Add(Button("Enable/Disable", () => _ = ToggleTenantAsync()));
        buttons.Controls.Add(Button("Remove", () => _ = RemoveTenantAsync()));
        buttons.Controls.Add(Button("Sync now", () => _ = TriggerConfiguredTenantSyncAsync()));

        page.Controls.Add(_tenants);
        page.Controls.Add(buttons);
        return page;
    }

    private TabPage BuildStatusPage()
    {
        var page = new TabPage("Status");
        _statusTenants.Columns.Add("Customer ID", 240);
        _statusTenants.Columns.Add("In flight", 70);
        _statusTenants.Columns.Add("License", 90);
        _statusTenants.Columns.Add("License detail", 180);
        _statusTenants.Columns.Add("Last sync", 90);
        _statusTenants.Columns.Add("Last error", 200);

        _statusHistory.Columns.Add("Completed", 150);
        _statusHistory.Columns.Add("Customer ID", 220);
        _statusHistory.Columns.Add("Status", 90);
        _statusHistory.Columns.Add("Created", 70);
        _statusHistory.Columns.Add("Updated", 70);
        _statusHistory.Columns.Add("Failed", 70);
        _statusHistory.Columns.Add("Error", 220);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(_statusMessage);
        buttons.Controls.Add(Button("Refresh status", () => _ = BeginRefreshVisiblePage()));
        buttons.Controls.Add(Button("Sync now", () => _ = TriggerSelectedSyncAsync()));

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 280,
        };
        split.Panel1.Controls.Add(_statusTenants);
        split.Panel2.Controls.Add(_statusHistory);

        page.Controls.Add(split);
        page.Controls.Add(buttons);
        return page;
    }

    private TabPage BuildLogsPage()
    {
        var page = new TabPage("Logs");
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(Button("Refresh", () => _ = BeginRefreshVisiblePage()));
        buttons.Controls.Add(Button("Open folder", OpenLogFolder));
        _logFiles.SelectedIndexChanged += (_, _) =>
        {
            if (!_suppressLogSelection)
            {
                _ = LoadSelectedLogAsync(CancellationToken.None);
            }
        };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 260,
        };
        split.Panel1.Controls.Add(_logFiles);
        split.Panel2.Controls.Add(_logContent);

        page.Controls.Add(split);
        page.Controls.Add(buttons);
        return page;
    }

    private TabPage BuildDiagnosticsPage()
    {
        var page = new TabPage("Diagnostics");
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(Button("Run diagnostics", () => _ = BeginRefreshVisiblePage()));
        page.Controls.Add(_diagnosticsOutput);
        page.Controls.Add(buttons);
        return page;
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

        var page = _tabs.SelectedIndex;
        _visibleRefreshPage = page;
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

    private async Task RefreshVisiblePageAsync(int page, CancellationTokenSource cts, bool preserveHostEdits)
    {
        try
        {
            switch (page)
            {
                case 0:
                    await RefreshServicePageAsync(cts.Token, preserveHostEdits);
                    break;
                case 1:
                    await RefreshTenantsPageAsync(cts.Token);
                    break;
                case 2:
                    await RefreshStatusAsync(cts.Token);
                    break;
                case 3:
                    await RefreshLogsAsync(cts.Token);
                    break;
                case 4:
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
        try
        {
            files = await Task.Run(() => ServiceLogCatalog.List(_rootDirectory), cancellationToken);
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

        _logContent.Text = $"No log files under {ServiceLogCatalog.DirectoryPath(_rootDirectory)}.";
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
            text = await Task.Run(
                () => ServiceLogCatalog.ReadTail(
                    path,
                    maxBytes: ServiceLogCatalog.DisplayMaxBytes,
                    maxLines: ServiceLogCatalog.DisplayMaxLines),
                cancellationToken);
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
        var directory = ServiceLogCatalog.DirectoryPath(_rootDirectory);
        Directory.CreateDirectory(directory);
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
            var snapshot = await _ipc.GetStatusAsync(cancellationToken: cancellationToken);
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
            var message = await _ipc.TriggerSyncAsync(customerId);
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

    private async Task RefreshServicePageAsync(CancellationToken cancellationToken, bool preserveHostEdits = false)
    {
        Report("Loading service…");
        SyncServiceStatus status;
        try
        {
            status = await Task.Run(() => _windowsService.GetStatus(), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !cancellationToken.IsCancellationRequested)
            {
                _serviceStateLabel.Text = $"Service: error — {ex.Message}";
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
            host = await RunStoreAsync(_hostStore.TryRead, cancellationToken);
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
    }

    private void BindHost(HostServiceConfig? host)
    {
        _bindingHost = true;
        try
        {
            _host = host;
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
            tenants = await RunStoreAsync(() => _tenantStore.List(), cancellationToken);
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
    }

    private async Task RefreshDiagnosticsAsync(CancellationToken cancellationToken)
    {
        Report("Running diagnostics…");
        string text;
        try
        {
            text = await RunStoreAsync(() => _diagnostics.Inspect().Format(), cancellationToken);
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
            await RunStoreAsync(() => _hostStore.Save(updated, sqlPassword, clinicKey), CancellationToken.None);

            var notes = new List<string> { "Host settings saved." };
            try
            {
                var applied = await _ipc.ReloadHostSettingsAsync();
                notes.Add(
                    $"Applied live: interval={applied.SyncIntervalSeconds}s, maxConcurrent={applied.MaxConcurrentTenants}.");
            }
            catch (Exception ex)
            {
                notes.Add("Live reload skipped: " + ex.Message);
            }

            if (cachesStale)
            {
                try
                {
                    notes.Add(await _ipc.InvalidateCachesAsync());
                }
                catch (Exception ex)
                {
                    notes.Add("Cache invalidation skipped: " + ex.Message);
                }
            }

            await RefreshServicePageAsync(CancellationToken.None);
            MessageBox.Show(this, string.Join(Environment.NewLine, notes), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            var invalidateCaches = RequiresCacheInvalidation(existing, request);
            await CancelRefreshAsync();
            var saved = await RunStoreAsync(() => _tenantStore.Upsert(request), CancellationToken.None);
            if (invalidateCaches)
            {
                try
                {
                    await _ipc.InvalidateCachesAsync(saved.Index.CustomerId);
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
            await RunStoreAsync(() => _tenantStore.SetEnabled(customerId, enabled), CancellationToken.None);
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
            await RunStoreAsync(() => _tenantStore.Remove(customerId, deleteFiles: true), CancellationToken.None);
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

    private async Task RunServiceActionAsync(Func<TimeSpan?, SyncServiceStatus> action)
    {
        if (_serviceActionInFlight)
        {
            return;
        }

        _serviceActionInFlight = true;
        SetServiceCommandButtonsEnabled(false);
        Report("Waiting for the service…");
        try
        {
            var status = await Task.Run(() => action(TimeSpan.FromSeconds(30)));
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
                var status = await Task.Run(() => _windowsService.GetStatus());
                if (!IsDisposed)
                {
                    BindServiceStatus(status);
                }
            }
            catch (Exception refreshEx)
            {
                if (!IsDisposed)
                {
                    _serviceStateLabel.Text = $"Service: error — {refreshEx.Message}";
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
        if (_startButton is not null)
        {
            _startButton.Enabled = enabled;
        }

        if (_stopButton is not null)
        {
            _stopButton.Enabled = enabled;
        }

        if (_restartButton is not null)
        {
            _restartButton.Enabled = enabled;
        }
    }

    private Task<T> RunStoreAsync<T>(Func<T> action, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            _storeGate.Wait(cancellationToken);
            try
            {
                return action();
            }
            finally
            {
                _storeGate.Release();
            }
        }, cancellationToken);

    private Task RunStoreAsync(Action action, CancellationToken cancellationToken) =>
        RunStoreAsync(
            () =>
            {
                action();
                return true;
            },
            cancellationToken);

    private static bool RequiresCacheInvalidation(ManagedTenant? existing, TenantUpsertRequest request)
    {
        if (existing is null
            || !string.IsNullOrWhiteSpace(request.RuntimeSqlPassword)
            || !string.IsNullOrWhiteSpace(request.ClinicApiKey))
        {
            return true;
        }

        var config = existing.Config;
        return !string.Equals(config.Server, request.Server.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(config.Database, request.Database.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(config.RuntimeSqlLogin, request.RuntimeSqlLogin.Trim(), StringComparison.Ordinal)
            || !string.Equals(config.ClinicApiUrl ?? "", request.ClinicApiUrl?.Trim() ?? "", StringComparison.OrdinalIgnoreCase);
    }

    private void Report(string message, bool error = false)
    {
        if (IsDisposed)
        {
            return;
        }

        _statusLabel.Text = message;
        _statusLabel.ForeColor = error ? Color.Firebrick : SystemColors.ControlText;
    }

    private static void AddLabeled(TableLayoutPanel panel, string label, Control control)
    {
        var row = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 8, 0) }, 0, row);
        control.Margin = new Padding(0, 4, 0, 0);
        panel.Controls.Add(control, 1, row);
    }

    private static Button Button(string text, Action onClick)
    {
        var button = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 8, 0) };
        button.Click += (_, _) => onClick();
        return button;
    }
}
