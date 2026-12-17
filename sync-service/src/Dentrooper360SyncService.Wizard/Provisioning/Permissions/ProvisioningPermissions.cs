namespace Dentrooper360SyncService.Wizard.Provisioning.Permissions;

internal readonly record struct ProvisioningPermissions(
    bool MasterAccessible,
    bool CanAlterAnyLogin,
    bool CanAlterAnyUser,
    bool CanCreateProcedure,
    bool CanAlterDboSchema,
    bool CanControlDatabase,
    IReadOnlyList<string> ProceduresWithoutGrant);
