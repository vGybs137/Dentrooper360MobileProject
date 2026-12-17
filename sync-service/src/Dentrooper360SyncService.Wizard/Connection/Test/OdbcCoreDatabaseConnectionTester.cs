using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Test;

internal sealed class OdbcCoreDatabaseConnectionTester : ICoreDatabaseConnectionTester
{
    private readonly IOdbcSqlProbe _probe;

    public OdbcCoreDatabaseConnectionTester(IOdbcSqlProbe probe)
    {
        _probe = probe;
    }

    public async Task<DatabaseConnectionTestResult> TestAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken)
    {
        var outcome = await Task.Run(() => _probe.Execute(configuration), cancellationToken).ConfigureAwait(false);
        return OdbcConnectionTestInterpreter.Interpret(configuration, outcome);
    }
}
