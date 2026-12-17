namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class ReadyPage
{
    public ReadyPage()
    {
        Summary = new Label { AutoSize = false, Width = 460, Height = 180 };
        Control = WizardPage.Create("Ready to install", "Review the settings, then install the service.", Summary);
    }

    public Panel Control { get; }

    public Label Summary { get; }
}
