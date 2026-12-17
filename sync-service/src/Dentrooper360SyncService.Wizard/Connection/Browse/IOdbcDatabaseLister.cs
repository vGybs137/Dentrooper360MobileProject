namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal interface IOdbcDatabaseLister
{
    OdbcDatabaseListOutcome List(CoreDatabaseConfiguration configuration);
}
