namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal static class InstallSummary
{
    public static string For(SetupRequest request)
    {
        var procedures = request.SynchronizationProceduresApplied
            ? "EXECUTE was granted on the packaged synchronization procedures."
            : "The runtime SQL login was not provisioned.";
        var cloudTenant = request.DeploymentMode == DeploymentMode.Cloud
            ? "\nRegistered as the first cloud tenant, using this SQL connection and runtime login."
            : "";
        return $"""
            Folder: {request.InstallFolder}
            Deployment mode: {(request.DeploymentMode == DeploymentMode.OnPremise ? "On-Premise" : "Cloud")}
            SQL Server: {request.SqlServer}
            Database: {request.DatabaseName}
            Runtime SQL login: {request.RuntimeSqlLogin}{cloudTenant}

            {procedures}
            The admin password was not saved. The runtime secret is stored for the service account.
            """;
    }
}
