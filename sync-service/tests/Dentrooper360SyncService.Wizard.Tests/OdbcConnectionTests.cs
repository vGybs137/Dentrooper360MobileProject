using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class OdbcConnectionTests
{
    private const string Password = "Sup3rSecret-Value";

    private static CoreDatabaseConfiguration Configuration(string server = "sql.example", string database = "CoreDb", string username = "admin") =>
        new(server, database, username, Password);

    [Fact]
    public async Task Valid_connection_succeeds_when_the_requested_database_opens()
    {
        var tester = Tester(OdbcProbeOutcome.Success("CoreDb"));

        var result = await tester.TestAsync(Configuration(), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(DatabaseConnectionTestFailure.None, result.Failure);
    }

    [Fact]
    public async Task Invalid_server_is_reported_without_the_password()
    {
        var log = new List<string>();
        var outcome = OdbcProbeOutcome.Failed("08001", 53, $"server was not found. PWD={Password}");
        var session = new CoreDatabaseConfigurationSession(Tester(outcome), log.Add);

        await session.TestAsync(Configuration("missing-host"));

        Assert.Equal(CoreDatabaseConnectionTestStatus.Failed, session.Status);
        Assert.Equal(OdbcConnectionTestInterpreter.ServerUnreachableMessage, session.FailureMessage);
        AssertDoesNotLeakSecret(log);
    }

    [Theory]
    [InlineData(4060, null)]
    [InlineData(911, null)]
    public async Task Invalid_database_is_reported_when_sql_cannot_open_it(int nativeError, string? sqlState)
    {
        var result = OdbcConnectionTestInterpreter.Interpret(
            Configuration(),
            OdbcProbeOutcome.Failed(sqlState, nativeError, "Cannot open database"));

        Assert.Equal(DatabaseConnectionTestFailure.DatabaseUnavailable, result.Failure);
        Assert.Equal(OdbcConnectionTestInterpreter.DatabaseUnavailableMessage, result.Message);
    }

    [Fact]
    public void Opened_connection_to_a_different_database_is_not_success()
    {
        var result = OdbcConnectionTestInterpreter.Interpret(Configuration(), OdbcProbeOutcome.Success("OtherDb"));

        Assert.False(result.Succeeded);
        Assert.Equal(DatabaseConnectionTestFailure.DatabaseUnavailable, result.Failure);
    }

    [Theory]
    [InlineData("28000", 18456)]
    [InlineData("28000", 0)]
    public void Invalid_credentials_are_reported_for_login_failures(string sqlState, int nativeError)
    {
        var result = OdbcConnectionTestInterpreter.Interpret(
            Configuration(),
            OdbcProbeOutcome.Failed(sqlState, nativeError, $"Login failed for user. PWD={Password}"));

        Assert.Equal(DatabaseConnectionTestFailure.InvalidCredentials, result.Failure);
        Assert.Equal(OdbcConnectionTestInterpreter.InvalidCredentialsMessage, result.Message);
        Assert.DoesNotContain(Password, result.SafeDetail);
        Assert.DoesNotContain("PWD=" + Password, result.SafeDetail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Missing_driver_is_reported_and_does_not_fall_back()
    {
        var result = OdbcConnectionTestInterpreter.Interpret(Configuration(), OdbcProbeOutcome.MissingDriver());

        Assert.Equal(DatabaseConnectionTestFailure.DriverUnavailable, result.Failure);
        Assert.Equal(OdbcConnectionTestInterpreter.DriverUnavailableMessage, result.Message);
        Assert.Equal("ODBC Driver 18 for SQL Server", OdbcDriver18.Name);
    }

    [Fact]
    public async Task Unknown_failure_logs_a_redacted_detail()
    {
        var log = new List<string>();
        var connectionString = OdbcConnectionString.Build(Configuration());
        var outcome = OdbcProbeOutcome.Failed("HY000", 17, connectionString);
        var session = new CoreDatabaseConfigurationSession(Tester(outcome), log.Add);

        await session.TestAsync(Configuration());

        Assert.Equal(OdbcConnectionTestInterpreter.UnknownMessage, session.FailureMessage);
        Assert.NotEmpty(log);
        AssertDoesNotLeakSecret(log);
        Assert.DoesNotContain(connectionString, string.Join('\n', log), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("server")]
    [InlineData("database")]
    [InlineData("username")]
    [InlineData("password")]
    public async Task Changing_a_field_invalidates_a_successful_test(string field)
    {
        var session = new CoreDatabaseConfigurationSession(Tester(OdbcProbeOutcome.Success("CoreDb")));
        var original = Configuration();
        await session.TestAsync(original);
        Assert.True(session.CanContinue(original));

        var edited = field switch
        {
            "server" => original with { Server = "other-host" },
            "database" => original with { Database = "OtherDb" },
            "username" => original with { Username = "other-user" },
            "password" => original with { Password = "different-secret" },
            _ => throw new InvalidOperationException(field),
        };
        session.OnFieldsChanged(edited);

        Assert.Equal(CoreDatabaseConnectionTestStatus.NotTested, session.Status);
        Assert.False(session.CanContinue(edited));
        Assert.False(session.CanContinue(original));
    }

    [Fact]
    public void Connection_string_uses_only_sql_authentication_and_driver_18()
    {
        var connectionString = OdbcConnectionString.Build(Configuration());

        Assert.Contains("ODBC Driver 18 for SQL Server", connectionString, StringComparison.Ordinal);
        Assert.Contains("Encrypt=Mandatory", connectionString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TrustServerCertificate=yes", connectionString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Encrypt=Optional", connectionString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("TrustServerCertificate=no", connectionString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Trusted_Connection", connectionString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Integrated Security", connectionString, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Untrusted_server_certificate_stays_a_validation_failure()
    {
        var outcome = OdbcProbeOutcome.Failed(
            "08001",
            -2146893019,
            "SSL Provider: The certificate chain was issued by an authority that is not trusted.");

        var result = OdbcConnectionTestInterpreter.Interpret(Configuration(), outcome);

        Assert.False(result.Succeeded);
        Assert.Equal(DatabaseConnectionTestFailure.CertificateNotTrusted, result.Failure);
        Assert.Equal(SqlTransportSecurity.CertificateMessage, result.Message);
        Assert.DoesNotContain(Password, result.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("TrustServerCertificate=yes", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static OdbcCoreDatabaseConnectionTester Tester(OdbcProbeOutcome outcome) =>
        new(new ScriptedOdbcProbe(outcome));

    private static void AssertDoesNotLeakSecret(IEnumerable<string> log)
    {
        var text = string.Join('\n', log);
        Assert.DoesNotContain(Password, text, StringComparison.Ordinal);
        Assert.DoesNotContain("PWD=" + Password, text, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class ScriptedOdbcProbe : IOdbcSqlProbe
    {
        private readonly OdbcProbeOutcome _outcome;
        private readonly TaskCompletionSource? _gate;

        public ScriptedOdbcProbe(OdbcProbeOutcome outcome, TaskCompletionSource? gate = null)
        {
            _outcome = outcome;
            _gate = gate;
        }

        public bool IsDriverInstalled { get; init; } = true;

        public OdbcProbeOutcome Execute(CoreDatabaseConfiguration configuration)
        {
            _gate?.Task.GetAwaiter().GetResult();
            return _outcome;
        }
    }
}
