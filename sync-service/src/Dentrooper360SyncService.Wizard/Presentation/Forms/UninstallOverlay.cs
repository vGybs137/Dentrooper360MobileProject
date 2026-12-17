namespace Dentrooper360SyncService.Wizard.Presentation.Forms;

internal static class UninstallOverlay
{
    public static Control Create(
        StoredServiceConfig config,
        bool removeSqlLogin,
        bool removeLogs,
        Action<string> setError,
        Action<bool> setRemoveSqlLogin,
        Action<bool> setRemoveLogs,
        Action<string, string> uninstall)
    {
        var removeLogin = new CheckBox { Text = "Remove the generated SQL login", AutoSize = true, Checked = removeSqlLogin };
        var removeLogFiles = new CheckBox { Text = "Remove installer logs", AutoSize = true, Checked = removeLogs };
        var credentials = new Panel { AutoSize = true, Visible = removeSqlLogin };
        var user = new TextBox { Width = 280 };
        var password = new TextBox { Width = 280, UseSystemPasswordChar = true };
        var fields = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        fields.Controls.Add(new Label { Text = $"SQL Server: {config.Server}", AutoSize = true });
        fields.Controls.Add(new Label { Text = $"Database: {config.Database}", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        fields.Controls.Add(new Label { Text = "Provisioning username", AutoSize = true, Margin = new Padding(0, 12, 0, 0) });
        fields.Controls.Add(user);
        fields.Controls.Add(new Label { Text = "Provisioning password", AutoSize = true, Margin = new Padding(0, 8, 0, 0) });
        fields.Controls.Add(password);
        credentials.Controls.Add(fields);
        removeLogin.CheckedChanged += (_, _) =>
        {
            credentials.Visible = removeLogin.Checked;
            setRemoveSqlLogin(removeLogin.Checked);
        };
        removeLogFiles.CheckedChanged += (_, _) => setRemoveLogs(removeLogFiles.Checked);
        var uninstallButton = new Button { Text = "Uninstall", AutoSize = true, Margin = new Padding(0, 16, 0, 0) };
        uninstallButton.Click += (_, _) =>
        {
            setError("");
            if (removeLogin.Checked && (string.IsNullOrWhiteSpace(user.Text) || password.Text.Length == 0))
            {
                setError("Enter the SQL account that can remove the generated login. The database will not be dropped.");
                return;
            }

            var provisioningUser = user.Text.Trim();
            var provisioningPassword = password.Text;
            password.Clear();
            uninstall(provisioningUser, provisioningPassword);
        };
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
        layout.Controls.Add(WizardPage.Note("Uninstall removes the Windows service and local runtime secret. The Core database and its data stay in place unless you also remove the generated SQL login."));
        layout.Controls.Add(removeLogin);
        layout.Controls.Add(removeLogFiles);
        layout.Controls.Add(credentials);
        layout.Controls.Add(uninstallButton);
        return layout;
    }
}
