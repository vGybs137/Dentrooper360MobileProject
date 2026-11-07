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

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildServicePage());
        tabs.TabPages.Add(BuildTenantsPage());
        tabs.TabPages.Add(BuildStatusPage());
        tabs.TabPages.Add(BuildLogsPage());
        tabs.TabPages.Add(BuildDiagnosticsPage());
        Controls.Add(tabs);

        Load += (_, _) => RefreshAll();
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
        servicePanel.Controls.Add(_serviceStateLabel);
        servicePanel.Controls.Add(Button("Refresh", RefreshAll));
        servicePanel.Controls.Add(Button("Start", () => RunServiceAction(_windowsService.Start)));
        servicePanel.Controls.Add(Button("Stop", () => RunServiceAction(_windowsService.Stop)));
        servicePanel.Controls.Add(Button("Restart", () => RunServiceAction(_windowsService.Restart)));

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
        buttons.Controls.Add(Button("Refresh", RefreshTenants));
        buttons.Controls.Add(Button("Add", AddTenant));
        buttons.Controls.Add(Button("Edit", EditTenant));
        buttons.Controls.Add(Button("Enable/Disable", ToggleTenant));
        buttons.Controls.Add(Button("Remove", RemoveTenant));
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
        buttons.Controls.Add(Button("Refresh status", () => _ = RefreshStatusAsync()));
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
        buttons.Controls.Add(Button("Refresh", RefreshLogs));
        buttons.Controls.Add(Button("Open folder", OpenLogFolder));
        _logFiles.SelectedIndexChanged += (_, _) => LoadSelectedLog();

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
        buttons.Controls.Add(Button("Run diagnostics", RefreshDiagnostics));
        page.Controls.Add(_diagnosticsOutput);
        page.Controls.Add(buttons);
        return page;
    }

    private void RefreshAll()
    {
        RefreshService();
        RefreshHost();
        RefreshTenants();
        _ = RefreshStatusAsync();
        RefreshLogs();
        RefreshDiagnostics();
    }

    private void RefreshLogs()
    {
        var selected = _logFiles.SelectedItem as ServiceLogFile;
        _logFiles.Items.Clear();
        foreach (var file in ServiceLogCatalog.List(_rootDirectory))
        {
            _logFiles.Items.Add(file);
        }

        _logFiles.DisplayMember = nameof(ServiceLogFile.Name);
        if (selected is not null)
        {
            for (var i = 0; i < _logFiles.Items.Count; i++)
            {
                if (_logFiles.Items[i] is ServiceLogFile item
                    && string.Equals(item.Path, selected.Path, StringComparison.OrdinalIgnoreCase))
                {
                    _logFiles.SelectedIndex = i;
                    return;
                }
            }
        }

        if (_logFiles.Items.Count > 0 && _logFiles.SelectedIndex < 0)
        {
            _logFiles.SelectedIndex = 0;
        }
        else if (_logFiles.Items.Count == 0)
        {
            _logContent.Text = $"No log files under {ServiceLogCatalog.DirectoryPath(_rootDirectory)}.";
        }
    }

    private void LoadSelectedLog()
    {
        if (_logFiles.SelectedItem is not ServiceLogFile file)
        {
            return;
        }

        try
        {
            _logContent.Text = ServiceLogCatalog.ReadTail(file.Path);
            _logContent.SelectionStart = _logContent.TextLength;
            _logContent.ScrollToCaret();
        }
        catch (Exception ex)
        {
            _logContent.Text = ex.Message;
        }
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

    private async Task RefreshStatusAsync()
    {
        try
        {
            var snapshot = await _ipc.GetStatusAsync();
            RenderStatus(snapshot);
            _statusMessage.Text = $"Updated {snapshot.CapturedAt.LocalDateTime:G}";
            _statusMessage.ForeColor = SystemColors.ControlText;
        }
        catch (Exception ex)
        {
            _statusMessage.Text = ex.Message;
            _statusMessage.ForeColor = Color.Firebrick;
            _statusTenants.Items.Clear();
            _statusHistory.Items.Clear();
        }
    }

    private void RenderStatus(SyncStatusSnapshot snapshot)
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
            await Task.Delay(500);
            await RefreshStatusAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshService()
    {
        var status = _windowsService.GetStatus();
        _serviceStateLabel.Text = $"Service: {status.State}" +
            (string.IsNullOrWhiteSpace(status.DisplayName) ? "" : $" ({status.DisplayName})");
    }

    private void RefreshHost()
    {
        try
        {
            _host = _hostStore.TryRead();
        }
        catch (Exception ex)
        {
            _host = null;
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        if (_host is null)
        {
            _modeLabel.Text = "(not installed / missing config)";
            _maxConcurrent.Value = 0;
            _syncIntervalSeconds.Value = 0;
            _hostServer.Text = "";
            _hostDatabase.Text = "";
            _hostLogin.Text = "";
            _hostClinicUrl.Text = "";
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

    private void RefreshTenants()
    {
        _tenants.Items.Clear();
        foreach (var tenant in _tenantStore.List())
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

    private void RefreshDiagnostics()
    {
        _diagnosticsOutput.Text = _diagnostics.Inspect(_windowsService.GetStatus()).Format();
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
            var secretsChanged = !string.IsNullOrWhiteSpace(_hostSqlPassword.Text)
                || !string.IsNullOrWhiteSpace(_hostClinicKey.Text);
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

            _hostStore.Save(
                updated,
                string.IsNullOrWhiteSpace(_hostSqlPassword.Text) ? null : _hostSqlPassword.Text,
                string.IsNullOrWhiteSpace(_hostClinicKey.Text) ? null : _hostClinicKey.Text);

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

            if (secretsChanged)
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

            RefreshAll();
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
            var secretsChanged = !string.IsNullOrWhiteSpace(request.RuntimeSqlPassword)
                || !string.IsNullOrWhiteSpace(request.ClinicApiKey)
                || existing is null;
            var saved = _tenantStore.Upsert(request);
            if (secretsChanged)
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

            RefreshTenants();
            RefreshDiagnostics();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ToggleTenant()
    {
        var selected = SelectedTenant();
        if (selected is null)
        {
            return;
        }

        try
        {
            _tenantStore.SetEnabled(selected.Index.CustomerId, !selected.Index.Enabled);
            RefreshTenants();
            RefreshDiagnostics();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RemoveTenant()
    {
        var selected = SelectedTenant();
        if (selected is null)
        {
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"Remove tenant {selected.Index.CustomerId} and delete its folder?",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _tenantStore.Remove(selected.Index.CustomerId, deleteFiles: true);
            RefreshTenants();
            RefreshDiagnostics();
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

    private void RunServiceAction(Func<TimeSpan?, SyncServiceStatus> action)
    {
        try
        {
            action(TimeSpan.FromSeconds(30));
            RefreshService();
            RefreshDiagnostics();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            RefreshService();
        }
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
