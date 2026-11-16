using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Manager.Forms;
using Dentrooper360SyncService.Manager.Theming;
using Dentrooper360SyncService.Manager.Workspace;

namespace Dentrooper360SyncService.Manager.Pages;

internal sealed class TenantsPage : UserControl
{
    private readonly ListView _tenants = new()
    {
        Dock = DockStyle.Fill,
        FullRowSelect = true,
        HideSelection = false,
        MultiSelect = false,
        View = View.Details,
    };

    private readonly Label _empty = new()
    {
        Text = "No tenants registered.",
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Visible = false,
    };

    private ManagerContext? _context;
    private ActivityPage? _activity;

    public event EventHandler? RefreshRequested;
    public event EventHandler? AddRequested;
    public event EventHandler? EditRequested;
    public event EventHandler? ToggleRequested;
    public event EventHandler? RemoveRequested;
    public event EventHandler? SyncRequested;

    public TenantsPage()
    {
        Font = ManagerTheme.Body;
        _tenants.Columns.Add("Customer ID", 260);
        _tenants.Columns.Add("Enabled", 80);
        _tenants.Columns.Add("Product", 120);
        _tenants.Columns.Add("Server", 160);
        _tenants.Columns.Add("Database", 160);
        _tenants.Columns.Add("Secrets", 140);

        var commands = ManagerTheme.Toolbar();
        commands.Controls.Add(Command("Refresh", () => RefreshRequested));
        commands.Controls.Add(Command("Add", () => AddRequested));
        commands.Controls.Add(Command("Edit", () => EditRequested));
        commands.Controls.Add(Command("Enable/Disable", () => ToggleRequested));
        commands.Controls.Add(Command("Remove", () => RemoveRequested));
        commands.Controls.Add(Command("Sync now", () => SyncRequested));

        var listHost = new Panel { Dock = DockStyle.Fill };
        listHost.Controls.Add(_tenants);
        listHost.Controls.Add(_empty);

        var body = ManagerTheme.PageBody();
        ManagerTheme.Stack(body, ManagerTheme.PageTitle("Tenants"), commands, listHost);
        Controls.Add(body);
    }

    public void Attach(ManagerContext context, ActivityPage activity)
    {
        _context = context;
        _activity = activity;
        RefreshRequested += (_, _) => context.RequestRefresh(false);
        AddRequested += (_, _) => _ = UpsertAsync(existing: null);
        EditRequested += (_, _) => Edit();
        ToggleRequested += (_, _) => _ = ToggleAsync();
        RemoveRequested += (_, _) => _ = RemoveAsync();
        SyncRequested += (_, _) => _ = SyncSelectedAsync();
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var context = _context ?? throw new InvalidOperationException("Tenants page is not attached.");
        context.Report("Loading tenants…");
        IReadOnlyList<ManagedTenant> tenants;
        try
        {
            tenants = (await context.Workspace.LoadTenantsAsync(cancellationToken)).Tenants;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!context.IsClosed && !cancellationToken.IsCancellationRequested)
            {
                _tenants.Items.Clear();
                context.Report(ex.Message, error: true);
            }

            return;
        }

        if (context.IsClosed || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        Bind(tenants);
        context.Report(tenants.Count == 0 ? "No tenants registered." : $"{tenants.Count} tenant(s).");
    }

    private void Edit()
    {
        var selected = SelectedTenant();
        if (selected is null || IsInstallationDefault(selected))
        {
            return;
        }

        _ = UpsertAsync(selected);
    }

    private async Task UpsertAsync(ManagedTenant? existing)
    {
        var context = _context ?? throw new InvalidOperationException("Tenants page is not attached.");
        using var dialog = new TenantEditForm(existing);
        if (dialog.ShowDialog(context.Owner) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var request = dialog.ToRequest();
            var invalidateCaches = ManagerWorkspace.RequiresCacheInvalidation(existing, request);
            await context.CancelRefreshAsync();
            var saved = await context.Workspace.UpsertTenantAsync(request);
            if (invalidateCaches)
            {
                try
                {
                    await context.Workspace.InvalidateCachesAsync(saved.Index.CustomerId);
                }
                catch (Exception ex)
                {
                    context.Warn("Tenant saved, but cache invalidation failed: " + ex.Message);
                }
            }

            await RefreshAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            context.Error(ex.Message);
        }
    }

    private async Task ToggleAsync()
    {
        var context = _context ?? throw new InvalidOperationException("Tenants page is not attached.");
        var selected = SelectedTenant();
        if (selected is null || IsInstallationDefault(selected))
        {
            return;
        }

        try
        {
            await context.CancelRefreshAsync();
            await context.Workspace.SetTenantEnabledAsync(selected.Index.CustomerId, !selected.Index.Enabled);
            await RefreshAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            context.Error(ex.Message);
        }
    }

    private async Task RemoveAsync()
    {
        var context = _context ?? throw new InvalidOperationException("Tenants page is not attached.");
        var selected = SelectedTenant();
        if (selected is null || IsInstallationDefault(selected))
        {
            return;
        }

        var customerId = selected.Index.CustomerId;
        if (!context.Confirm($"Remove tenant {customerId} and delete its folder?"))
        {
            return;
        }

        try
        {
            await context.CancelRefreshAsync();
            await context.Workspace.RemoveTenantAsync(customerId);
            await RefreshAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            context.Error(ex.Message);
        }
    }

    private async Task SyncSelectedAsync()
    {
        var activity = _activity ?? throw new InvalidOperationException("Tenants page is not attached.");
        var selected = SelectedTenant();
        if (selected is null)
        {
            return;
        }

        await activity.TriggerSyncAsync(selected.Index.CustomerId);
    }

    private bool IsInstallationDefault(ManagedTenant tenant)
    {
        if (!tenant.IsInstallationDefault)
        {
            return false;
        }

        var context = _context ?? throw new InvalidOperationException("Tenants page is not attached.");
        context.Info("This customer is the installed on-premise service. Change it on the Service page.");
        return true;
    }

    private ManagedTenant? SelectedTenant()
    {
        var context = _context ?? throw new InvalidOperationException("Tenants page is not attached.");
        if (_tenants.SelectedItems.Count == 0)
        {
            context.Info("Select a tenant first.");
            return null;
        }

        return _tenants.SelectedItems[0].Tag as ManagedTenant;
    }

    private void Bind(IReadOnlyList<ManagedTenant> tenants)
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

        _empty.Visible = tenants.Count == 0;
        _tenants.Visible = tenants.Count > 0;
    }

    private static Button Command(string text, Func<EventHandler?> handler)
    {
        var button = ManagerTheme.Command(text);
        button.Click += (_, _) => handler()?.Invoke(button, EventArgs.Empty);
        return button;
    }
}
