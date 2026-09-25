using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard;

internal readonly record struct CoreDatabaseConfiguration(string Server, string Database, string Username, string Password);

internal enum CoreDatabaseConnectionTestStatus
{
    NotTested,
    Testing,
    Succeeded,
    Failed,
}

internal enum DatabaseConnectionTestFailure
{
    None,
    ServerUnreachable,
    DatabaseUnavailable,
    InvalidCredentials,
    DriverUnavailable,
    Unknown,
    CertificateNotTrusted,
}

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

internal interface ICoreDatabaseConnectionTester
{
    Task<DatabaseConnectionTestResult> TestAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken);
}

internal static class OdbcDriver18
{
    public const string Name = "ODBC Driver 18 for SQL Server";

    public static bool IsInstalled()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\ODBC\ODBCINST.INI\ODBC Drivers");
        return string.Equals(key?.GetValue(Name) as string, "Installed", StringComparison.OrdinalIgnoreCase);
    }
}

internal static class OdbcSecret
{
    public static string Redact(string? text, string password)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        var redacted = string.IsNullOrEmpty(password)
            ? text
            : text.Replace(password, "[redacted]", StringComparison.Ordinal);
        return Regex.Replace(redacted, @"(?i)(PWD\s*=\s*)([^;]*)", "$1[redacted]");
    }
}

internal static class OdbcConnectionString
{
    public static string Build(CoreDatabaseConfiguration configuration)
    {
        var builder = new OdbcConnectionStringBuilder
        {
            Driver = OdbcDriver18.Name,
        };
        builder["Server"] = configuration.Server;
        builder["Database"] = configuration.Database;
        builder["UID"] = configuration.Username;
        builder["PWD"] = configuration.Password;
        SqlTransportSecurity.Apply(builder);
        builder["Connect Timeout"] = "15";
        return builder.ConnectionString;
    }
}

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

internal interface IOdbcSqlProbe
{
    bool IsDriverInstalled { get; }

    OdbcProbeOutcome Execute(CoreDatabaseConfiguration configuration);
}

internal sealed class SqlServerOdbcProbe : IOdbcSqlProbe
{
    public bool IsDriverInstalled => OdbcDriver18.IsInstalled();

    public OdbcProbeOutcome Execute(CoreDatabaseConfiguration configuration)
    {
        if (!IsDriverInstalled)
        {
            return OdbcProbeOutcome.MissingDriver();
        }

        try
        {
            using var connection = new OdbcConnection(OdbcConnectionString.Build(configuration));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_NAME()";
            var name = command.ExecuteScalar() as string;
            return OdbcProbeOutcome.Success(name);
        }
        catch (OdbcException ex)
        {
            var error = ex.Errors.Count > 0 ? ex.Errors[0] : null;
            return OdbcProbeOutcome.Failed(error?.SQLState, error?.NativeError ?? 0, OdbcSecret.Redact(ex.Message, configuration.Password));
        }
        catch (Exception ex)
        {
            return OdbcProbeOutcome.Failed(null, 0, OdbcSecret.Redact(ex.Message, configuration.Password));
        }
    }
}

internal static class OdbcConnectionTestInterpreter
{
    public const string ServerUnreachableMessage =
        "The SQL Server could not be reached. Verify the server name, network connection, and SQL Server availability.";

    public const string InvalidCredentialsMessage =
        "The SQL Server rejected the supplied credentials. Verify the username and password.";

    public const string DatabaseUnavailableMessage =
        "The specified database could not be opened. Verify the database name and that the account has access to it.";

    public const string DriverUnavailableMessage =
        "The required SQL Server ODBC driver is not installed on this computer.";

    public const string UnknownMessage = "The Core database connection could not be verified.";

    public static DatabaseConnectionTestResult Interpret(CoreDatabaseConfiguration configuration, OdbcProbeOutcome outcome)
    {
        if (outcome.DriverMissing)
        {
            return DatabaseConnectionTestResult.Fail(DriverUnavailableMessage, DatabaseConnectionTestFailure.DriverUnavailable, "ODBC Driver 18 for SQL Server is not installed.");
        }

        if (outcome.Opened)
        {
            if (string.Equals(outcome.DatabaseName, configuration.Database, StringComparison.OrdinalIgnoreCase))
            {
                return DatabaseConnectionTestResult.Ok();
            }

            return DatabaseConnectionTestResult.Fail(
                DatabaseUnavailableMessage,
                DatabaseConnectionTestFailure.DatabaseUnavailable,
                "The connected database name did not match the requested database.");
        }

        var failure = Classify(outcome);
        var detail = OdbcSecret.Redact(
            $"ODBC SQLSTATE {outcome.SqlState ?? "n/a"}, native error {outcome.NativeError}. {outcome.ErrorMessage}",
            configuration.Password);
        var message = failure == DatabaseConnectionTestFailure.CertificateNotTrusted
            ? SqlTransportSecurity.CertificateMessage
            : MessageFor(failure);
        return DatabaseConnectionTestResult.Fail(message, failure, detail);
    }

    private static DatabaseConnectionTestFailure Classify(OdbcProbeOutcome outcome)
    {
        if (string.Equals(outcome.SqlState, "IM002", StringComparison.OrdinalIgnoreCase)
            || string.Equals(outcome.SqlState, "IM003", StringComparison.OrdinalIgnoreCase)
            || outcome.ErrorMessage.Contains("Data source name not found", StringComparison.OrdinalIgnoreCase))
        {
            return DatabaseConnectionTestFailure.DriverUnavailable;
        }

        if (SqlTransportSecurity.IsUntrustedCertificate(outcome.ErrorMessage))
        {
            return DatabaseConnectionTestFailure.CertificateNotTrusted;
        }

        if (outcome.NativeError is 18456
            || string.Equals(outcome.SqlState, "28000", StringComparison.OrdinalIgnoreCase)
            || outcome.ErrorMessage.Contains("Login failed", StringComparison.OrdinalIgnoreCase))
        {
            return DatabaseConnectionTestFailure.InvalidCredentials;
        }

        if (outcome.NativeError is 4060 or 911 or 5120
            || outcome.ErrorMessage.Contains("Cannot open database", StringComparison.OrdinalIgnoreCase))
        {
            return DatabaseConnectionTestFailure.DatabaseUnavailable;
        }

        if (outcome.NativeError is 2 or 53 or 40 or 258 or 10060 or 11001 or -2 or -1
            || string.Equals(outcome.SqlState, "08001", StringComparison.OrdinalIgnoreCase)
            || string.Equals(outcome.SqlState, "08S01", StringComparison.OrdinalIgnoreCase)
            || string.Equals(outcome.SqlState, "HYT00", StringComparison.OrdinalIgnoreCase)
            || outcome.ErrorMessage.Contains("server was not found", StringComparison.OrdinalIgnoreCase)
            || outcome.ErrorMessage.Contains("network-related", StringComparison.OrdinalIgnoreCase)
            || outcome.ErrorMessage.Contains("timeout expired", StringComparison.OrdinalIgnoreCase))
        {
            return DatabaseConnectionTestFailure.ServerUnreachable;
        }

        return DatabaseConnectionTestFailure.Unknown;
    }

    private static string MessageFor(DatabaseConnectionTestFailure failure) => failure switch
    {
        DatabaseConnectionTestFailure.ServerUnreachable => ServerUnreachableMessage,
        DatabaseConnectionTestFailure.InvalidCredentials => InvalidCredentialsMessage,
        DatabaseConnectionTestFailure.DatabaseUnavailable => DatabaseUnavailableMessage,
        DatabaseConnectionTestFailure.DriverUnavailable => DriverUnavailableMessage,
        DatabaseConnectionTestFailure.CertificateNotTrusted => SqlTransportSecurity.CertificateMessage,
        _ => UnknownMessage,
    };
}

internal sealed class OdbcCoreDatabaseConnectionTester : ICoreDatabaseConnectionTester
{
    private readonly IOdbcSqlProbe _probe;

    public OdbcCoreDatabaseConnectionTester(IOdbcSqlProbe probe)
    {
        _probe = probe;
    }

    public async Task<DatabaseConnectionTestResult> TestAsync(CoreDatabaseConfiguration configuration, CancellationToken cancellationToken)
    {
        var outcome = await Task.Run(() => _probe.Execute(configuration), cancellationToken).ConfigureAwait(false);
        return OdbcConnectionTestInterpreter.Interpret(configuration, outcome);
    }
}
