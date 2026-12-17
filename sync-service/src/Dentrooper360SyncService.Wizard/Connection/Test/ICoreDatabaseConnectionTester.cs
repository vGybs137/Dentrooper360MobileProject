using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Test;

internal interface ICoreDatabaseConnectionTester
{
    Task<DatabaseConnectionTestResult> TestAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken);
}
