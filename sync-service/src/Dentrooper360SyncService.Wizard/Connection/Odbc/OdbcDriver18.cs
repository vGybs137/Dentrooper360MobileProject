using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Odbc;

internal static class OdbcDriver18
{
    public const string Name = "ODBC Driver 18 for SQL Server";

    public static bool IsInstalled()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\ODBC\ODBCINST.INI\ODBC Drivers");
        return string.Equals(key?.GetValue(Name) as string, "Installed", StringComparison.OrdinalIgnoreCase);
    }
}
