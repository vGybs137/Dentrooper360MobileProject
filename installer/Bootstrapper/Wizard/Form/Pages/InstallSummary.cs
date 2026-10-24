namespace Dentrooper360SyncService.Wizard.Wizard;

internal static class InstallSummary
{
    public static string For(SetupRequest request)
    {
        var procedures = request.SynchronizationProceduresApplied
            ? "EXECUTE was granted on the packaged synchronization procedures."
            : "The runtime SQL login was not provisioned.";
        return $"""
            Folder: {request.InstallFolder}
            Deployment mode: {(request.DeploymentMode == DeploymentMode.OnPremise ? "On-Premise" : "Cloud")}
            SQL Server: {request.SqlServer}
            Database: {request.DatabaseName}
            Runtime SQL login: {request.RuntimeSqlLogin}

            {procedures}
            The admin password was not saved. The runtime secret is stored for the service account.
            """;
    }
}
