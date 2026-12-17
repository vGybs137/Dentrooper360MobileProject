namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class ProvisionPage
{
    public ProvisionPage()
    {
        Status = new Label { AutoSize = false, Width = 460, Height = 100 };
        Control = WizardPage.Create("SQL access", "The installer creates the service SQL login and checks its permissions.", Status);
    }

    public Panel Control { get; }

    public Label Status { get; }
}
