using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Test;

internal readonly record struct DatabaseConnectionTestResult(
    bool Succeeded,
    string Message,
    DatabaseConnectionTestFailure Failure = DatabaseConnectionTestFailure.None,
    string? SafeDetail = null)
{
    public static DatabaseConnectionTestResult Ok() => new(true, "");

    public static DatabaseConnectionTestResult Fail(string message, DatabaseConnectionTestFailure failure, string? safeDetail = null) =>
        new(false, message, failure, safeDetail);
}
