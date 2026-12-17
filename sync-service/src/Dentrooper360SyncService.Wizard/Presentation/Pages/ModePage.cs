namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class ModePage
{
    public ModePage()
    {
        OnPremise = new RadioButton { Text = "On-Premise", AutoSize = true };
        Cloud = new RadioButton { Text = "Cloud", AutoSize = true };
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        layout.Controls.Add(OnPremise);
        layout.Controls.Add(Cloud);
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(460, 0),
            Text = "Both modes continue to Core database configuration.",
        });
        Control = WizardPage.Create("Deployment mode", "Choose how this agent is deployed.", layout);
    }

    public Panel Control { get; }

    public RadioButton OnPremise { get; }

    public RadioButton Cloud { get; }
}
