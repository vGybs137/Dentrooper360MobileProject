using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class SqlBrowseTests
{
    [Fact]
    public void Browse_connect_text_lists_each_server()
    {
        var servers = SqlServerListParser.FromBrowseConnect("SERVER:Server={WINSERVER,MYBOX\\INSTANCE};UID:Login ID=?;PWD:Password=?;");

        Assert.Equal(["WINSERVER", @"MYBOX\INSTANCE"], servers);
    }

    [Fact]
    public void Local_instances_use_the_machine_name()
    {
        var servers = SqlServerListParser.FromLocalInstances(["MSSQLSERVER", "CLINIC"], "SQLHOST");

        Assert.Equal(["SQLHOST", @"SQLHOST\CLINIC"], servers);
    }

    [Fact]
    public async Task Server_list_includes_local_and_network_names()
    {
        var browser = new OdbcCoreSqlBrowser(
            new FakeDiscovery(["SQLHOST", "SQLHOST", @"OTHER\APP"]),
            new FakeLister(OdbcDatabaseListOutcome.Success(["Core"])));

        var result = await browser.ListServersAsync(CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(["SQLHOST", @"OTHER\APP"], result.Names);
    }

    [Fact]
    public async Task Database_list_returns_accessible_databases()
    {
        var browser = new OdbcCoreSqlBrowser(
            new FakeDiscovery([]),
            new FakeLister(OdbcDatabaseListOutcome.Success(["Core", "Archive"])));

        var result = await browser.ListDatabasesAsync(new CoreDatabaseConfiguration("SQLHOST", "", "admin", "secret"), CancellationToken.None);

        Assert.Equal(["Core", "Archive"], result.Names);
    }

    [Fact]
    public async Task Database_browse_failure_does_not_log_the_password()
    {
        const string password = "Sup3rSecret-Value";
        var browser = new OdbcCoreSqlBrowser(
            new FakeDiscovery([]),
            new FakeLister(OdbcDatabaseListOutcome.FromFailure(OdbcProbeOutcome.Failed("28000", 18456, $"Login failed. PWD={password}"))));

        var result = await browser.ListDatabasesAsync(new CoreDatabaseConfiguration("SQLHOST", "", "admin", password), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(OdbcConnectionTestInterpreter.InvalidCredentialsMessage, result.Message);
        Assert.DoesNotContain(password, result.Message);
        Assert.DoesNotContain(password, result.SafeDetail);
        Assert.DoesNotContain("PWD=" + password, result.SafeDetail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Missing_servers_are_reported_without_failing_the_page()
    {
        var browser = new OdbcCoreSqlBrowser(new FakeDiscovery([]), new FakeLister(OdbcDatabaseListOutcome.Success([])));

        var result = await browser.ListServersAsync(CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(OdbcCoreSqlBrowser.NoServersMessage, result.Message);
    }

    private sealed class FakeDiscovery : ISqlServerDiscovery
    {
        private readonly IReadOnlyList<string> _names;

        public FakeDiscovery(IReadOnlyList<string> names) => _names = names;

        public IReadOnlyList<string> Discover() => _names;
    }

    private sealed class FakeLister : IOdbcDatabaseLister
    {
        private readonly OdbcDatabaseListOutcome _outcome;

        public FakeLister(OdbcDatabaseListOutcome outcome) => _outcome = outcome;

        public OdbcDatabaseListOutcome List(CoreDatabaseConfiguration configuration) => _outcome;
    }
}
