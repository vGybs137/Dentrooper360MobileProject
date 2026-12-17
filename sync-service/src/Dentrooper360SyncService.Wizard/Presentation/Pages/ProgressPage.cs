namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class ProgressPage
{
    public ProgressPage()
    {
        Status = new Label { AutoSize = false, Height = 40, Width = 460, Text = "Installing..." };
        Bar = new ProgressBar { Minimum = 0, Maximum = 100, Width = 460 };
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        layout.Controls.Add(Status);
        layout.Controls.Add(Bar);
        Control = WizardPage.Create("Installing", "Copying files and registering the service.", layout);
    }

    public Panel Control { get; }

    public Label Status { get; }

    public ProgressBar Bar { get; }
}
