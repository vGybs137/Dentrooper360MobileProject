namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal interface ICoreSqlBrowser
{
    Task<SqlBrowseListResult> ListServersAsync(CancellationToken cancellationToken);

    Task<SqlBrowseListResult> ListDatabasesAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken);
}
