namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class LocationPage
{
    public LocationPage(string folder)
    {
        Folder = new TextBox { Width = 460, Text = folder };
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        layout.Controls.Add(new Label { Text = "Installation folder", AutoSize = true });
        layout.Controls.Add(Folder);
        Control = WizardPage.Create("Installation location", "Files are installed for all users.", layout);
    }

    public Panel Control { get; }

    public TextBox Folder { get; }
}
