namespace Dentrooper360SyncService.Wizard.Provisioning.Permissions;

internal static class ProvisioningCapabilityPolicy
{
    public const string InsufficientMessage =
        "The SQL login can connect, but it does not have permission to provision the runtime login. It must be able to access master, create and manage the SQL login, create the database user, create or alter the stored procedures, and grant EXECUTE.";

    public static bool IsSufficient(ProvisioningPermissions permissions)
    {
        if (!permissions.MasterAccessible || !permissions.CanAlterAnyLogin || !permissions.CanAlterAnyUser)
        {
            return false;
        }

        var canDefineProcedures = permissions.CanControlDatabase
            || (permissions.CanCreateProcedure && permissions.CanAlterDboSchema);
        return canDefineProcedures && permissions.ProceduresWithoutGrant.Count == 0;
    }
}
