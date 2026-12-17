namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class UpgradeOverlay
{
    public static Control Create(string summary, bool needsProvisioning, Action continueProvisioning, Action upgrade)
    {
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        layout.Controls.Add(WizardPage.Note(summary));
        var action = new Button
        {
            Text = needsProvisioning ? "Continue" : "Upgrade",
            AutoSize = true,
            Margin = new Padding(0, 16, 0, 0),
        };
        action.Click += (_, _) =>
        {
            if (needsProvisioning)
            {
                continueProvisioning();
                return;
            }

            upgrade();
        };
        layout.Controls.Add(action);
        return layout;
    }
}
