using Dentrooper360SyncService.Manager.Forms;
using Dentrooper360SyncService.Manager.Theming;
using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class ActivityPage : UserControl
{
    private readonly Label _statusMessage = new()
    {
        AutoSize = true,
        MinimumSize = new Size(8, 0),
        Margin = new Padding(0, 6, 12, 8),
    };

    private readonly ListView _tenants = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        View = View.Details,
    };

    private readonly ListView _history = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        View = View.Details,
    };

    private ManagerContext? _context;

    public CheckBox AutoRefresh { get; } = new()
    {
        Text = "Auto-refresh",
        Checked = true,
        AutoSize = true,
        Margin = new Padding(8, 4, 0, 8),
    };

    public event EventHandler? RefreshRequested;
    public event EventHandler? SyncRequested;

    public ActivityPage()
    {
        Font = ManagerTheme.Body;
        _tenants.Columns.Add("Customer ID", 240);
        _tenants.Columns.Add("In flight", 80);
        _tenants.Columns.Add("License", 90);
        _tenants.Columns.Add("License detail", 180);
        _tenants.Columns.Add("Last sync", 100);
        _tenants.Columns.Add("Last error", 220);

        _history.Columns.Add("Completed", 160);
        _history.Columns.Add("Customer ID", 220);
        _history.Columns.Add("Status", 90);
        _history.Columns.Add("Created", 70);
        _history.Columns.Add("Updated", 70);
        _history.Columns.Add("Failed", 70);
        _history.Columns.Add("Error", 240);

        var commands = ManagerTheme.Toolbar();
        commands.Controls.Add(_statusMessage);
        commands.Controls.Add(Command("Refresh", () => RefreshRequested));
        commands.Controls.Add(Command("Sync now", () => SyncRequested));
        commands.Controls.Add(AutoRefresh);

        var split = new RatioSplitContainer(0.55)
        {
            Orientation = Orientation.Horizontal,
        };
        split.Panel1.Controls.Add(_tenants);
        split.Panel2.Controls.Add(_history);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Activity"), commands, split);
        Controls.Add(body);
    }

    public void Attach(ManagerContext context)
    {
        _context = context;
        RefreshRequested += (_, _) => context.RequestRefresh(false);
        SyncRequested += (_, _) => _ = TriggerSelectedAsync();
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        var context = _context ?? throw new InvalidOperationException("Activity page is not attached.");
        context.Report("Loading status…");
        try
        {
            var snapshot = (await context.Workspace.LoadActivityAsync(cancellationToken)).Status;
            if (context.IsClosed || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            Render(snapshot);
            var updated = $"Updated {snapshot.CapturedAt.LocalDateTime:G}";
            _statusMessage.Text = updated;
            _statusMessage.ForeColor = SystemColors.ControlText;
            context.Report(updated);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (context.IsClosed || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            _statusMessage.Text = ex.Message;
            _statusMessage.ForeColor = Color.Firebrick;
            _tenants.Items.Clear();
            _history.Items.Clear();
            context.Report(ex.Message, error: true);
        }
    }

    public async Task TriggerSyncAsync(string customerId)
    {
        var context = _context ?? throw new InvalidOperationException("Activity page is not attached.");
        try
        {
            var message = await context.Workspace.TriggerSyncAsync(customerId);
            _statusMessage.Text = message;
            _statusMessage.ForeColor = SystemColors.ControlText;
            context.Report(message);
            await Task.Delay(500);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            context.Error(ex.Message);
        }
    }

    private async Task TriggerSelectedAsync()
    {
        var context = _context ?? throw new InvalidOperationException("Activity page is not attached.");
        if (_tenants.SelectedItems.Count == 0)
        {
            context.Info("Select a tenant status row first.");
            return;
        }

        var customerId = _tenants.SelectedItems[0].Tag as string ?? _tenants.SelectedItems[0].Text;
        await TriggerSyncAsync(customerId);
    }

    private void Render(SyncStatusSnapshot snapshot)
    {
        _tenants.BeginUpdate();
        _history.BeginUpdate();
        try
        {
            _tenants.Items.Clear();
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
                _tenants.Items.Add(item);
            }

            _history.Items.Clear();
            foreach (var entry in snapshot.History)
            {
                var item = new ListViewItem(entry.CompletedAt.LocalDateTime.ToString("G"));
                item.SubItems.Add(entry.CustomerId);
                item.SubItems.Add(entry.Status.ToString());
                item.SubItems.Add(entry.CreatedCount.ToString());
                item.SubItems.Add(entry.UpdatedCount.ToString());
                item.SubItems.Add(entry.FailedCount.ToString());
                item.SubItems.Add(entry.ErrorMessage ?? "");
                _history.Items.Add(item);
            }
        }
        finally
        {
            _tenants.EndUpdate();
            _history.EndUpdate();
        }
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
