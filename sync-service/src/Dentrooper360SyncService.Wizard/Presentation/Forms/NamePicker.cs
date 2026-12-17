namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class NamePicker
{
    public static void Show(
        IWin32Window owner,
        SqlBrowseListResult result,
        string title,
        Action<string> apply,
        Action<string> setError,
        Action<string>? log)
    {
        if (!string.IsNullOrWhiteSpace(result.SafeDetail))
        {
            log?.Invoke(result.SafeDetail);
        }

        if (!result.Succeeded)
        {
            setError(result.Message);
            return;
        }

        var selected = Pick(owner, title, result.Names);
        if (selected is not null)
        {
            apply(selected);
        }
    }

    private static string? Pick(IWin32Window owner, string title, IReadOnlyList<string> names)
    {
        using var dialog = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(360, 300),
        };
        var list = new ListBox { Dock = DockStyle.Fill };
        foreach (var name in names)
        {
            list.Items.Add(name);
        }

        if (list.Items.Count > 0)
        {
            list.SelectedIndex = 0;
        }

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 40,
            Padding = new Padding(8),
        };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 80 };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        dialog.Controls.Add(list);
        dialog.Controls.Add(buttons);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        list.DoubleClick += (_, _) =>
        {
            if (list.SelectedItem is not null)
            {
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            }
        };
        return dialog.ShowDialog(owner) == DialogResult.OK ? list.SelectedItem as string : null;
    }
}
