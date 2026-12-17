using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Odbc;

internal interface IOdbcSqlProbe
{
    bool IsDriverInstalled { get; }

    OdbcProbeOutcome Execute(CoreDatabaseConfiguration configuration);
}
