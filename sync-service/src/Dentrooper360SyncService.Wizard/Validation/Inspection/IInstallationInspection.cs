namespace Dentrooper360SyncService.Wizard.Validation.Inspection;

internal interface IInstallationInspection
{
    InstallationFacts Inspect(SetupRequest request);
}
