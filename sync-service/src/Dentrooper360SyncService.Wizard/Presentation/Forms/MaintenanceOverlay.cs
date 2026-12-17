namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class MaintenanceOverlay
{
    public static Control Create(string summary, Action repair, Action reconfigure, Action uninstall)
    {
        var repairButton = new Button { Text = "Repair", Width = 160 };
        var reconfigureButton = new Button { Text = "Reconfigure", Width = 160, Margin = new Padding(0, 8, 0, 0) };
        var uninstallButton = new Button { Text = "Uninstall", Width = 160, Margin = new Padding(0, 8, 0, 0) };
        repairButton.Click += (_, _) => repair();
        reconfigureButton.Click += (_, _) => reconfigure();
        uninstallButton.Click += (_, _) => uninstall();
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        layout.Controls.Add(WizardPage.Note(summary));
        layout.Controls.Add(repairButton);
        layout.Controls.Add(reconfigureButton);
        layout.Controls.Add(uninstallButton);
        return layout;
    }
}
