using Dentrooper360SyncService.Management.Configuration.Tenant;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class TenantEditForm : Form
{
    private readonly TextBox _customerId = new();
    private readonly CheckBox _enabled = new() { Text = "Enabled", Checked = true, AutoSize = true };
    private readonly TextBox _productId = new();
    private readonly TextBox _directory = new();
    private readonly TextBox _server = new();
    private readonly TextBox _database = new();
    private readonly TextBox _runtimeSqlLogin = new();
    private readonly TextBox _clinicApiUrl = new();
    private readonly TextBox _runtimeSqlPassword = new() { UseSystemPasswordChar = true };
    private readonly TextBox _clinicApiKey = new() { UseSystemPasswordChar = true };
    private readonly bool _isNew;

    public TenantEditForm(ManagedTenant? existing = null)
    {
        _isNew = existing is null;
        Text = _isNew ? "Add Tenant" : "Edit Tenant";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 420);
        ShowInTaskbar = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(12),
            AutoSize = true,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddRow(string label, Control control, string? note = null)
        {
            var row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 8, 0) }, 0, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 4, 0, 0);
            layout.Controls.Add(control, 1, row);
            if (note is not null)
            {
                var noteRow = layout.RowCount++;
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.Controls.Add(new Label
                {
                    Text = note,
                    AutoSize = true,
                    ForeColor = SystemColors.GrayText,
                    Margin = new Padding(0, 0, 0, 4),
                }, 1, noteRow);
            }
        }

        AddRow("Customer ID", _customerId);
        AddRow("Enabled", _enabled);
        AddRow("Product ID", _productId);
        AddRow("Directory", _directory, "Optional. Defaults to customer ID.");
        AddRow("SQL Server", _server);
        AddRow("Database", _database);
        AddRow("Runtime SQL login", _runtimeSqlLogin);
        AddRow("Clinic API URL", _clinicApiUrl);
        AddRow(
            "SQL password",
            _runtimeSqlPassword,
            _isNew ? "Required." : "Leave blank to keep the existing secret.");
        AddRow(
            "Clinic API key",
            _clinicApiKey,
            _isNew ? "Required." : "Leave blank to keep the existing secret.");

        if (existing is not null)
        {
            _customerId.Text = existing.Index.CustomerId;
            _customerId.ReadOnly = true;
            _enabled.Checked = existing.Index.Enabled;
            _productId.Text = existing.Index.ProductId ?? existing.Config.ProductId ?? "";
            _directory.Text = existing.Index.Directory ?? "";
            _server.Text = existing.Config.Server;
            _database.Text = existing.Config.Database;
            _runtimeSqlLogin.Text = existing.Config.RuntimeSqlLogin;
            _clinicApiUrl.Text = existing.Config.ClinicApiUrl ?? "";
        }

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12),
            Height = 52,
        };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var save = new Button { Text = "Save", DialogResult = DialogResult.OK, AutoSize = true };
        AcceptButton = save;
        CancelButton = cancel;
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(save);

        Controls.Add(layout);
        Controls.Add(buttons);
    }

    public TenantUpsertRequest ToRequest()
    {
        return new TenantUpsertRequest
        {
            CustomerId = _customerId.Text.Trim(),
            Enabled = _enabled.Checked,
            Directory = string.IsNullOrWhiteSpace(_directory.Text) ? null : _directory.Text.Trim(),
            ProductId = string.IsNullOrWhiteSpace(_productId.Text) ? null : _productId.Text.Trim(),
            Server = _server.Text.Trim(),
            Database = _database.Text.Trim(),
            RuntimeSqlLogin = _runtimeSqlLogin.Text.Trim(),
            ClinicApiUrl = _clinicApiUrl.Text.Trim(),
            RuntimeSqlPassword = string.IsNullOrWhiteSpace(_runtimeSqlPassword.Text) ? null : _runtimeSqlPassword.Text,
            ClinicApiKey = string.IsNullOrWhiteSpace(_clinicApiKey.Text) ? null : _clinicApiKey.Text,
        };
    }
}
