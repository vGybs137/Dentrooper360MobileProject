using Dentrooper360SyncService.Management.Configuration;

namespace Dentrooper360SyncService.Manager.Forms;

internal sealed class MainForm : Form
{
    public MainForm()
    {
        Text = "Dentrooper 360 Sync Service Manager";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(720, 480);
        Size = new Size(900, 600);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(16),
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var title = new Label
        {
            AutoSize = true,
            Font = new Font(Font.FontFamily, 14f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 12),
            Text = "Sync Service Manager",
        };

        var summary = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(840, 0),
            Text = string.Join(
                Environment.NewLine,
                "Administrative console for the Dentrooper 360 Synchronization Service.",
                "Closing this window does not stop synchronization.",
                string.Empty,
                $"Config root: {SyncServicePaths.DefaultRootDirectory}",
                $"Windows service: {SyncServicePaths.WindowsServiceName}"),
        };

        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(summary, 0, 1);
        Controls.Add(layout);
    }
}
