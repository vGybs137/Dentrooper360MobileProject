namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class WizardFrame
{
    public static void Attach(Form form, IReadOnlyList<Panel> pages, Panel overlay, Label error, Button back, Button next, Button cancel)
    {
        form.Text = "Dentrooper 360 Synchronization Service";
        form.FormBorderStyle = FormBorderStyle.FixedDialog;
        form.MaximizeBox = false;
        form.MinimizeBox = false;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.ClientSize = new Size(560, 500);

        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
        foreach (var page in pages)
        {
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            content.Controls.Add(page);
        }

        overlay.Visible = false;
        content.Controls.Add(overlay);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(12, 8, 12, 8),
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(next);
        buttons.Controls.Add(back);
        error.Dock = DockStyle.Bottom;
        error.Padding = new Padding(16, 0, 16, 0);

        form.Controls.Add(content);
        form.Controls.Add(error);
        form.Controls.Add(buttons);
    }
}
