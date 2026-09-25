using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard;

internal readonly record struct SqlBrowseListResult(bool Succeeded, IReadOnlyList<string> Names, string Message, string? SafeDetail = null)
{
    public static SqlBrowseListResult Ok(IReadOnlyList<string> names) => new(true, names, "");

    public static SqlBrowseListResult Fail(string message, string? safeDetail = null) => new(false, [], message, safeDetail);
}

internal interface ICoreSqlBrowser
{
    Task<SqlBrowseListResult> ListServersAsync(CancellationToken cancellationToken);

    Task<SqlBrowseListResult> ListDatabasesAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken);
}

internal interface ISqlServerDiscovery
{
    IReadOnlyList<string> Discover();
}

internal interface IOdbcDatabaseLister
{
    OdbcDatabaseListOutcome List(CoreDatabaseConfiguration configuration);
}

internal readonly record struct OdbcDatabaseListOutcome(bool Opened, IReadOnlyList<string> Names, OdbcProbeOutcome Failure)
{
    public static OdbcDatabaseListOutcome Success(IReadOnlyList<string> names) => new(true, names, default);

    public static OdbcDatabaseListOutcome FromFailure(OdbcProbeOutcome failure) => new(false, [], failure);
}

internal static class SqlServerListParser
{
    public static IReadOnlyList<string> FromBrowseConnect(string? browseResult)
    {
        if (string.IsNullOrWhiteSpace(browseResult))
        {
            return [];
        }

        var match = System.Text.RegularExpressions.Regex.Match(browseResult, @"Server=\{([^{}]*)\}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return [];
        }

        return match.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<string> FromLocalInstances(IEnumerable<string> instanceNames, string machineName)
    {
        var names = new List<string>();
        foreach (var instanceName in instanceNames)
        {
            if (string.IsNullOrWhiteSpace(instanceName))
            {
                continue;
            }

            names.Add(instanceName.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase)
                ? machineName
                : machineName + "\\" + instanceName);
        }

        return names
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}

internal sealed class SqlServerDiscovery : ISqlServerDiscovery
{
    public IReadOnlyList<string> Discover()
    {
        var names = new List<string>();
        names.AddRange(SqlServerListParser.FromLocalInstances(ReadLocalInstanceNames(), Environment.MachineName));
        names.AddRange(SqlServerListParser.FromBrowseConnect(TryBrowseConnect()));
        return names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static IEnumerable<string> ReadLocalInstanceNames()
    {
        foreach (var path in new[]
        {
            @"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL",
            @"SOFTWARE\WOW6432Node\Microsoft\Microsoft SQL Server\Instance Names\SQL",
        })
        {
            using var key = Registry.LocalMachine.OpenSubKey(path);
            if (key is null)
            {
                continue;
            }

            foreach (var name in key.GetValueNames())
            {
                yield return name;
            }
        }
    }

    private static string TryBrowseConnect()
    {
        if (!OdbcDriver18.IsInstalled())
        {
            return "";
        }

        try
        {
            return OdbcServerBrowse.BrowseServers();
        }
        catch (Exception)
        {
            return "";
        }
    }
}

internal static class OdbcServerBrowse
{
    private const short SqlHandleEnvironment = 1;
    private const short SqlHandleConnection = 2;
    private const int SqlAttributeOdbcVersion = 200;
    private const int SqlOdbcVersion3 = 3;
    private const short SqlNeedData = 99;
    private const short SqlNullTerminated = -3;

    public static string BrowseServers()
    {
        var environment = IntPtr.Zero;
        var connection = IntPtr.Zero;
        try
        {
            if (!SqlSucceeded(SQLAllocHandle(SqlHandleEnvironment, IntPtr.Zero, out environment)))
            {
                return "";
            }

            if (!SqlSucceeded(SQLSetEnvAttr(environment, SqlAttributeOdbcVersion, (IntPtr)SqlOdbcVersion3, 0)))
            {
                return "";
            }

            if (!SqlSucceeded(SQLAllocHandle(SqlHandleConnection, environment, out connection)))
            {
                return "";
            }

            var buffer = new char[8192];
            var inConnection = "DRIVER={" + OdbcDriver18.Name + "};";
            var result = SQLBrowseConnectW(connection, inConnection, SqlNullTerminated, buffer, (short)buffer.Length, out var length);
            if (result != SqlNeedData && !SqlSucceeded(result))
            {
                return "";
            }

            var count = length > 0 && length < buffer.Length ? length : Array.IndexOf(buffer, '\0');
            if (count < 0)
            {
                count = buffer.Length;
            }

            return new string(buffer, 0, count);
        }
        finally
        {
            if (connection != IntPtr.Zero)
            {
                SQLFreeHandle(SqlHandleConnection, connection);
            }

            if (environment != IntPtr.Zero)
            {
                SQLFreeHandle(SqlHandleEnvironment, environment);
            }
        }
    }

    private static bool SqlSucceeded(short result) => result is 0 or 1;

    [DllImport("odbc32.dll", CharSet = CharSet.Unicode)]
    private static extern short SQLAllocHandle(short handleType, IntPtr inputHandle, out IntPtr outputHandle);

    [DllImport("odbc32.dll")]
    private static extern short SQLSetEnvAttr(IntPtr environmentHandle, int attribute, IntPtr value, int stringLength);

    [DllImport("odbc32.dll", CharSet = CharSet.Unicode)]
    private static extern short SQLBrowseConnectW(
        IntPtr connectionHandle,
        string inConnectionString,
        short inStringLength,
        char[] outConnectionString,
        short bufferLength,
        out short outStringLength);

    [DllImport("odbc32.dll")]
    private static extern short SQLFreeHandle(short handleType, IntPtr handle);
}

internal sealed class OdbcDatabaseLister : IOdbcDatabaseLister
{
    public OdbcDatabaseListOutcome List(CoreDatabaseConfiguration configuration)
    {
        if (!OdbcDriver18.IsInstalled())
        {
            return OdbcDatabaseListOutcome.FromFailure(OdbcProbeOutcome.MissingDriver());
        }

        try
        {
            using var connection = new OdbcConnection(OdbcConnectionString.Build(configuration with { Database = "master" }));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT name
                FROM sys.databases
                WHERE HAS_DBACCESS(name) = 1
                  AND name <> N'tempdb'
                ORDER BY name
                """;
            var names = new List<string>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetString(0) is { Length: > 0 } name)
                {
                    names.Add(name);
                }
            }

            return OdbcDatabaseListOutcome.Success(names);
        }
        catch (OdbcException ex)
        {
            var error = ex.Errors.Count > 0 ? ex.Errors[0] : null;
            return OdbcDatabaseListOutcome.FromFailure(OdbcProbeOutcome.Failed(
                error?.SQLState,
                error?.NativeError ?? 0,
                OdbcSecret.Redact(ex.Message, configuration.Password)));
        }
        catch (Exception ex)
        {
            return OdbcDatabaseListOutcome.FromFailure(OdbcProbeOutcome.Failed(null, 0, OdbcSecret.Redact(ex.Message, configuration.Password)));
        }
    }
}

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
