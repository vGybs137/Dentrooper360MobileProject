namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class WelcomePage
{
    public Panel Control { get; } = WizardPage.Create(
        "Welcome",
        "This wizard installs the Dentrooper 360 Synchronization Service.",
        new Label
        {
            Text = "The service runs in the background. The connection to the Core database is collected for both On-Premise and Cloud.",
            AutoSize = true,
            MaximumSize = new Size(460, 0),
        });
}
