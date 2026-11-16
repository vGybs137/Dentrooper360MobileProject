using Dentrooper360SyncService.Manager.Theming;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class ManagerHeader : TableLayoutPanel
{
    private readonly Label _state = new()
    {
        AutoSize = true,
        Text = "Checking…",
        Margin = new Padding(0, 0, 16, 0),
    };

    private readonly Label _mode = new() { AutoSize = true };

    public ManagerHeader()
    {
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        ColumnCount = 1;
        BackColor = SystemColors.ControlLight;
        Padding = new Padding(ManagerTheme.PagePadding, 12, ManagerTheme.PagePadding, 12);
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var statusRow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = Padding.Empty,
        };
        statusRow.Controls.Add(_state);
        statusRow.Controls.Add(_mode);
        Controls.Add(new Label
        {
            Text = "Dentrooper 360 Sync Service",
            Font = ManagerTheme.Header,
            AutoSize = true,
            Margin = Padding.Empty,
        }, 0, 0);
        Controls.Add(statusRow, 0, 1);
    }

    public void ShowState(string text, Color color)
    {
        _state.Text = text;
        _state.ForeColor = color;
    }

    public void ShowMode(string text) => _mode.Text = text;
}
