using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Test;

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
