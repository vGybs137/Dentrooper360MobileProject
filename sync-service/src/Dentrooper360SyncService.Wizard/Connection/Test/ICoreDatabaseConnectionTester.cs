namespace Dentrooper360SyncService.Wizard.Connection.Test;

internal interface ICoreDatabaseConnectionTester
{
    Task<DatabaseConnectionTestResult> TestAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken);
}
