using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal readonly record struct SqlBrowseListResult(bool Succeeded, IReadOnlyList<string> Names, string Message, string? SafeDetail = null)
{
    public static SqlBrowseListResult Ok(IReadOnlyList<string> names) => new(true, names, "");

    public static SqlBrowseListResult Fail(string message, string? safeDetail = null) => new(false, [], message, safeDetail);
}
