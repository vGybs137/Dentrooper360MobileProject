namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class WizardDatabaseFlow(
    SetupRequest request,
    DatabasePage page,
    CoreDatabaseConfigurationSession session,
    ICoreSqlBrowser browser,
    Action<string>? log,
    IWin32Window owner,
    Action<string> setError,
    Action refresh)
{
    public bool Browsing { get; private set; }

    public void ApplyToRequest()
    {
        var configuration = page.Configuration;
        request.SqlServer = configuration.Server;
        request.DatabaseName = configuration.Database;
        request.ProvisioningUser = configuration.Username;
        request.ProvisioningPassword = configuration.Password;
    }

    public void ShowStatus()
    {
        page.Status.Text = $"Connection status: {session.StatusText}";
        if (session.Status == CoreDatabaseConnectionTestStatus.Failed && session.FailureMessage is not null)
        {
            setError(session.FailureMessage);
        }
    }

    public void OnFieldsChanged()
    {
        session.OnFieldsChanged(page.Configuration);
        ShowStatus();
        refresh();
    }

    public async Task TestAsync()
    {
        setError("");
        ApplyToRequest();
        var test = session.TestAsync(page.Configuration);
        ShowStatus();
        refresh();
        await test;
        ShowStatus();
        refresh();
    }

    public async Task BrowseServersAsync()
    {
        Browsing = true;
        setError("");
        refresh();
        try
        {
            var result = await browser.ListServersAsync(CancellationToken.None);
            NamePicker.Show(owner, result, "SQL Server", selected => page.Server.Text = selected, setError, log);
        }
        finally
        {
            Browsing = false;
            refresh();
        }
    }

    public async Task BrowseDatabasesAsync()
    {
        ApplyToRequest();
        if (string.IsNullOrWhiteSpace(request.SqlServer) || request.SqlServer.Contains(';')
            || string.IsNullOrWhiteSpace(request.ProvisioningUser) || request.ProvisioningUser.Contains(';')
            || string.IsNullOrEmpty(request.ProvisioningPassword))
        {
            setError("Enter the SQL Server, username, and password before browsing databases.");
            return;
        }

        Browsing = true;
        setError("");
        refresh();
        try
        {
            var result = await browser.ListDatabasesAsync(page.Configuration, CancellationToken.None);
            NamePicker.Show(owner, result, "Database", selected => page.Database.Text = selected, setError, log);
        }
        finally
        {
            Browsing = false;
            refresh();
        }
    }
}
