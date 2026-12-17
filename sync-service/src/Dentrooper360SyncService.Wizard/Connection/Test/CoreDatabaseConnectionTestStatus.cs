using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Test;

internal enum CoreDatabaseConnectionTestStatus
{
    NotTested,
    Testing,
    Succeeded,
    Failed,
}
