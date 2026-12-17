namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class FinishedPage
{
    public FinishedPage()
    {
        Result = new Label { AutoSize = false, Height = 80, Width = 460 };
        Control = WizardPage.Create("Complete", "Installation result.", Result);
    }

    public Panel Control { get; }

    public Label Result { get; }
}
