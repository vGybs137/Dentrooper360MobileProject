using Dentrooper360SyncService.Management.Configuration.Tenant;
using Dentrooper360SyncService.Manager.Theming;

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
    private readonly TableLayoutPanel _layout = new();
    private readonly bool _isNew;

    public TenantEditForm(ManagedTenant? existing = null)
    {
        _isNew = existing is null;
        Text = _isNew ? "Add Tenant" : "Edit Tenant";
        Font = ManagerTheme.Body;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(ManagerTheme.PagePadding);
        MinimumSize = new Size(560, 420);

        _layout.Dock = DockStyle.Top;
        _layout.AutoSize = true;
        _layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _layout.ColumnCount = 2;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ManagerTheme.LabelColumn));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _layout.HandleCreated += (_, _) => FitLabelColumn();
        _layout.DpiChangedAfterParent += (_, _) => FitLabelColumn();

        void AddRow(string label, Control control, string? note = null)
        {
            var row = _layout.RowCount++;
            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 8, 0) }, 0, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 4, 0, 0);
            _layout.Controls.Add(control, 1, row);
            if (note is not null)
            {
                var noteRow = _layout.RowCount++;
                _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _layout.Controls.Add(new Label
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
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(0, 12, 0, 0),
            WrapContents = false,
        };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var save = new Button { Text = "Save", AutoSize = true };
        save.Click += (_, _) =>
        {
            var error = ValidateInput();
            if (error is not null)
            {
                DialogResult = DialogResult.None;
                MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
        };
        AcceptButton = save;
        CancelButton = cancel;
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(save);

        Controls.Add(buttons);
        Controls.Add(_layout);
    }

    private void FitLabelColumn()
    {
        var width = (int)Math.Ceiling(ManagerTheme.LabelColumn * Math.Max(1f, _layout.DeviceDpi / 96f));
        if (_layout.ColumnStyles[0].Width != width)
        {
            _layout.ColumnStyles[0].Width = width;
        }
    }

    private string? ValidateInput()
    {
        if (!Guid.TryParse(_customerId.Text.Trim(), out var customerId) || customerId == Guid.Empty)
        {
            return "Customer ID must be a non-empty GUID.";
        }

        if (string.IsNullOrWhiteSpace(_server.Text)
            || string.IsNullOrWhiteSpace(_database.Text)
            || string.IsNullOrWhiteSpace(_runtimeSqlLogin.Text))
        {
            return "SQL Server, database, and runtime SQL login are required.";
        }

        if (string.IsNullOrWhiteSpace(_clinicApiUrl.Text))
        {
            return "Clinic API URL is required.";
        }

        if (_isNew && string.IsNullOrWhiteSpace(_runtimeSqlPassword.Text))
        {
            return "SQL password is required for a new tenant.";
        }

        if (_isNew && string.IsNullOrWhiteSpace(_clinicApiKey.Text))
        {
            return "Clinic API key is required for a new tenant.";
        }

        return null;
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
