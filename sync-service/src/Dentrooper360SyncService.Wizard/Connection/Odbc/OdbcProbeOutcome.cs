using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Odbc;

internal readonly record struct OdbcProbeOutcome(
    bool Opened,
    bool DriverMissing,
    string? DatabaseName,
    string? SqlState,
    int NativeError,
    string ErrorMessage)
{
    public static OdbcProbeOutcome Success(string? databaseName) => new(true, false, databaseName, null, 0, "");

    public static OdbcProbeOutcome MissingDriver() => new(false, true, null, "IM002", 0, "");

    public static OdbcProbeOutcome Failed(string? sqlState, int nativeError, string errorMessage) =>
        new(false, false, null, sqlState, nativeError, errorMessage);
}
