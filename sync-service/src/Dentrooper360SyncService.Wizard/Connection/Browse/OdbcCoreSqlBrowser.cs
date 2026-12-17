using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal sealed class OdbcCoreSqlBrowser : ICoreSqlBrowser
{
    public const string NoServersMessage = "No SQL Server instances were found on this computer or the local network. Enter the server name directly.";

    public const string NoDatabasesMessage = "No databases were available to this account.";

    private readonly ISqlServerDiscovery _servers;
    private readonly IOdbcDatabaseLister _databases;

    public OdbcCoreSqlBrowser(ISqlServerDiscovery servers, IOdbcDatabaseLister databases)
    {
        _servers = servers;
        _databases = databases;
    }

    public OdbcCoreSqlBrowser()
        : this(new SqlServerDiscovery(), new OdbcDatabaseLister())
    {
    }

    public async Task<SqlBrowseListResult> ListServersAsync(CancellationToken cancellationToken)
    {
        var names = await Task.Run(_servers.Discover, cancellationToken).ConfigureAwait(false);
        var unique = names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return unique.Length == 0
            ? SqlBrowseListResult.Fail(NoServersMessage)
            : SqlBrowseListResult.Ok(unique);
    }

    public async Task<SqlBrowseListResult> ListDatabasesAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken)
    {
        var outcome = await Task.Run(() => _databases.List(configuration), cancellationToken).ConfigureAwait(false);
        if (!outcome.Opened)
        {
            var failure = OdbcConnectionTestInterpreter.Interpret(configuration with { Database = "master" }, outcome.Failure);
            return SqlBrowseListResult.Fail(failure.Message, failure.SafeDetail);
        }

        return outcome.Names.Count == 0
            ? SqlBrowseListResult.Fail(NoDatabasesMessage)
            : SqlBrowseListResult.Ok(outcome.Names);
    }
}
