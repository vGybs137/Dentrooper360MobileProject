namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class PrerequisitesPage
{
    public PrerequisitesPage()
    {
        var facts = MachinePrerequisites.Detect();
        Passed = facts.Passed;
        Control = WizardPage.Create(
            "Prerequisites",
            "Setup installs the .NET 10 desktop runtime when it is missing, then checks the machine before copying files.",
            new Label { AutoSize = false, Width = 460, Height = 220, Text = facts.Description });
    }

    public Panel Control { get; }

    public bool Passed { get; }
}
