namespace Dentrooper360SyncService.Wizard.Silent.Policy;

internal static class SilentInstallPolicy
{
    public const string PasswordOnCommandLineMessage = "The provisioning password cannot be passed on the command line. Use SQL_PROVISIONING_PASSWORD_FILE.";
    public const string SqlAuthenticationRequiredMessage = "SQL Authentication is required for On-Premise and Cloud.";
    public const string SqlArgumentsRequiredMessage = "SQL_SERVER, SQL_DATABASE, SQL_PROVISIONING_USER, and SQL_PROVISIONING_PASSWORD_FILE are required.";
    public const string AlreadyInstalledMessage = "Dentrooper 360 Synchronization Service is already installed. Use /repair, /uninstall, or RECONFIGURE=1.";
    public const string ReconfigureRequiredMessage = "The stored runtime SQL configuration is missing or could not be used. Reconfigure is required.";

    public static SilentDecision Decide(
        SetupEntry entry,
        SilentArguments arguments,
        UpgradeSqlPath upgradePath,
        bool runtimeConnects)
    {
        if (arguments.PasswordOnCommandLine)
        {
            return SilentDecision.Fail(PasswordOnCommandLineMessage);
        }

        if (!IsSqlAuthentication(arguments.ProvisioningAuth))
        {
            return SilentDecision.Fail(SqlAuthenticationRequiredMessage);
        }

        if (entry == SetupEntry.BlockedDowngrade)
        {
            return SilentDecision.Fail(MaintenanceCompletionPolicy.DowngradeMessage);
        }

        if (entry == SetupEntry.NotInstalled)
        {
            return SilentDecision.Ok(SilentStep.None, false);
        }

        if (entry == SetupEntry.Uninstall)
        {
            if (arguments.RemoveSqlLogin && string.IsNullOrWhiteSpace(arguments.PasswordFile))
            {
                return SilentDecision.Fail("REMOVE_SQL_LOGIN=1 requires SQL_PROVISIONING_PASSWORD_FILE. The database is not dropped.");
            }

            if (arguments.RemoveSqlLogin && string.IsNullOrWhiteSpace(arguments.ProvisioningUser))
            {
                return SilentDecision.Fail("REMOVE_SQL_LOGIN=1 requires SQL_PROVISIONING_USER. The database is not dropped.");
            }

            return SilentDecision.Ok(SilentStep.Uninstall, arguments.RemoveSqlLogin);
        }

        if (entry == SetupEntry.Repair)
        {
            return SilentDecision.Ok(SilentStep.Repair, false);
        }

        if (entry == SetupEntry.Upgrade)
        {
            if (upgradePath is UpgradeSqlPath.ConfigMissing or UpgradeSqlPath.PackageInvalid)
            {
                return SilentDecision.Fail(ReconfigureRequiredMessage);
            }

            if (upgradePath == UpgradeSqlPath.Reprovision || !runtimeConnects)
            {
                if (!HasProvisioningSecret(arguments))
                {
                    return SilentDecision.Fail(runtimeConnects
                        ? "The SQL package version increased. " + SqlArgumentsRequiredMessage
                        : MaintenanceCompletionPolicy.StoredLoginFailedMessage);
                }

                return SilentDecision.Ok(SilentStep.UpgradeReprovision, true);
            }

            return SilentDecision.Ok(SilentStep.UpgradeRetest, false);
        }

        if (entry == SetupEntry.Reconfigure)
        {
            if (!HasCoreSqlArguments(arguments))
            {
                return SilentDecision.Fail(SqlArgumentsRequiredMessage);
            }

            return SilentDecision.Ok(SilentStep.Reconfigure, true);
        }

        if (entry == SetupEntry.Maintenance)
        {
            return SilentDecision.Fail(AlreadyInstalledMessage);
        }

        if (!string.IsNullOrWhiteSpace(arguments.DeploymentMode) && !TryParseMode(arguments.DeploymentMode, out _))
        {
            return SilentDecision.Fail("DEPLOYMENT_MODE must be OnPremise or Cloud.");
        }

        if (!HasCoreSqlArguments(arguments))
        {
            return SilentDecision.Fail(SqlArgumentsRequiredMessage);
        }

        return SilentDecision.Ok(SilentStep.FreshInstall, true);
    }

    public static bool TryParseMode(string value, out DeploymentMode mode)
    {
        if (value.Equals("OnPremise", StringComparison.OrdinalIgnoreCase))
        {
            mode = DeploymentMode.OnPremise;
            return true;
        }

        if (value.Equals("Cloud", StringComparison.OrdinalIgnoreCase))
        {
            mode = DeploymentMode.Cloud;
            return true;
        }

        mode = DeploymentMode.Unspecified;
        return false;
    }

    private static bool IsSqlAuthentication(string auth) =>
        string.IsNullOrWhiteSpace(auth) || auth.Equals("Sql", StringComparison.OrdinalIgnoreCase);

    private static bool HasProvisioningSecret(SilentArguments arguments) =>
        !string.IsNullOrWhiteSpace(arguments.ProvisioningUser) && !string.IsNullOrWhiteSpace(arguments.PasswordFile);

    private static bool HasCoreSqlArguments(SilentArguments arguments) =>
        TryParseMode(arguments.DeploymentMode, out _)
        && !string.IsNullOrWhiteSpace(arguments.SqlServer)
        && !string.IsNullOrWhiteSpace(arguments.SqlDatabase)
        && HasProvisioningSecret(arguments);
}
