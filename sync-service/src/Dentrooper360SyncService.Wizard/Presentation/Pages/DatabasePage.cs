namespace Dentrooper360SyncService.Wizard.Presentation.Pages;

internal sealed class DatabasePage
{
    public DatabasePage()
    {
        Server = new TextBox { Width = 220 };
        Database = new TextBox { Width = 220 };
        Username = new TextBox { Width = 320 };
        Password = new TextBox { Width = 320, UseSystemPasswordChar = true };
        BrowseServers = new Button { Text = "Browse...", Width = 90 };
        BrowseDatabases = new Button { Text = "Browse...", Width = 90 };
        TestConnection = new Button { Text = "Test Connection", AutoSize = true };
        Status = new Label { AutoSize = true, Text = "Connection status: Not tested" };

        var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Width = 480 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        WizardPage.AddRow(layout, "SQL Server", WizardPage.FieldWithBrowse(Server, BrowseServers));
        WizardPage.AddRow(layout, "Database", WizardPage.FieldWithBrowse(Database, BrowseDatabases));
        WizardPage.AddRow(layout, "Username", Username);
        WizardPage.AddRow(layout, "Password", Password);
        var stack = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        stack.Controls.Add(layout);
        stack.Controls.Add(TestConnection);
        stack.Controls.Add(Status);
        Control = WizardPage.Create(
            "Core Database Configuration",
            "SQL Authentication is required for On-Premise and Cloud. This account provisions the database and is not saved as the service password.",
            stack);
    }

    public Panel Control { get; }

    public TextBox Server { get; }

    public TextBox Database { get; }

    public TextBox Username { get; }

    public TextBox Password { get; }

    public Button BrowseServers { get; }

    public Button BrowseDatabases { get; }

    public Button TestConnection { get; }

    public Label Status { get; }

    public CoreDatabaseConfiguration Configuration =>
        new(Server.Text.Trim(), Database.Text.Trim(), Username.Text.Trim(), Password.Text);
}
