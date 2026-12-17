namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class WizardPage
{
    public static Panel Create(string heading, string intro, Control body)
    {
        var page = new Panel();
        var title = new Label { Text = heading, Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoSize = true, Dock = DockStyle.Top };
        var text = new Label { Text = intro, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 8, 0, 12), MaximumSize = new Size(500, 0) };
        body.Dock = DockStyle.Top;
        page.Controls.Add(body);
        page.Controls.Add(text);
        page.Controls.Add(title);
        return page;
    }

    public static Label Note(string text) => new()
    {
        AutoSize = true,
        MaximumSize = new Size(460, 0),
        Text = text,
    };

    public static Control FieldWithBrowse(TextBox field, Button browse)
    {
        var host = new TableLayoutPanel { ColumnCount = 2, Width = 320, Height = 28, Margin = new Padding(0) };
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        host.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        field.Dock = DockStyle.Fill;
        field.Margin = new Padding(0, 2, 6, 2);
        browse.Dock = DockStyle.Fill;
        browse.Margin = new Padding(0, 2, 0, 2);
        host.Controls.Add(field, 0, 0);
        host.Controls.Add(browse, 1, 0);
        return host;
    }

    public static void AddRow(TableLayoutPanel layout, string label, Control editor)
    {
        var row = layout.RowCount;
        layout.RowCount = row + 1;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 8, 0, 0) }, 0, row);
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        editor.Margin = new Padding(0, 4, 0, 4);
        layout.Controls.Add(editor, 1, row);
    }
}
