namespace Dentrooper360SyncService.Wizard.Connection.Odbc;

internal interface IOdbcSqlProbe
{
    bool IsDriverInstalled { get; }

    OdbcProbeOutcome Execute(CoreDatabaseConfiguration configuration);
}
