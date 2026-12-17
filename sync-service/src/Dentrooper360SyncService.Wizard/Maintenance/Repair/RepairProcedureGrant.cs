namespace Dentrooper360SyncService.Wizard.Maintenance.Repair;

/// <summary>
/// A newer procedure package has to be granted to the login already in use.
/// Repair uses this so a new procedure does not require a new login.
/// </summary>
internal static class RepairProcedureGrant
{
    public const string CredentialsRequiredMessage =
        "Repair must grant the current procedures to the existing runtime login. Supply the provisioning account. A new login is not required.";

    public static bool PackageIsNewer(int storedSchemaVersion, int packageSchemaVersion) =>
        packageSchemaVersion > storedSchemaVersion;
}
