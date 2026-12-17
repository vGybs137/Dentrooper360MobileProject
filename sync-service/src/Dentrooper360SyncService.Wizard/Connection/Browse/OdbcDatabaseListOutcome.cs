using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal readonly record struct OdbcDatabaseListOutcome(bool Opened, IReadOnlyList<string> Names, OdbcProbeOutcome Failure)
{
    public static OdbcDatabaseListOutcome Success(IReadOnlyList<string> names) => new(true, names, default);

    public static OdbcDatabaseListOutcome FromFailure(OdbcProbeOutcome failure) => new(false, [], failure);
}
