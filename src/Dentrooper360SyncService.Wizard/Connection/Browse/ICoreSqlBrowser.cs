using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection;

internal interface ICoreSqlBrowser
{
    Task<SqlBrowseListResult> ListServersAsync(CancellationToken cancellationToken);

    Task<SqlBrowseListResult> ListDatabasesAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken);
}
