using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal interface IOdbcDatabaseLister
{
    OdbcDatabaseListOutcome List(CoreDatabaseConfiguration configuration);
}
