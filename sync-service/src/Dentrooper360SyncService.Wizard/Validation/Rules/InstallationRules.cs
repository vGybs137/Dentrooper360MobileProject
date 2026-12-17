using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Rules;

internal static class InstallationRules
{
    public const string ServiceFilesMessage = "Dentrooper360SyncService.exe or appsettings.json is missing from the installation folder.";
    public const string DevelopmentSettingsMessage = "appsettings.Development.json must not be installed.";
    public const string RuntimeConfigurationMessage = "The service configuration or runtime secret is missing.";
    public const string ConfigurationAclMessage = "The service configuration is not restricted to Administrators, SYSTEM, and the service account.";
    public const string InstallerLogsMessage = "The installer log directory is missing.";
    public const string DotNetRuntimeMessage = "The .NET 10 runtime is not installed.";
    public const string ServiceRegistrationMessage = "Dentrooper360SyncService is not registered.";
    public const string ServiceBinaryMessage = "The Windows service executable is not the installed Dentrooper360SyncService.exe.";
    public const string DelayedAutoStartMessage = "The Windows service is not set to Delayed Auto Start.";
    public const string ServiceAccountMessage = "The Windows service is not running as NT SERVICE\\Dentrooper360SyncService.";
    public const string ServiceRunningMessage = "Dentrooper360SyncService did not reach the Running state.";
    public const string ProcessImageMessage = "The running service process is not under the installation folder.";

    public static InstallationValidationResult Evaluate(InstallationFacts facts)
    {
        if (!facts.ExecutableExists || !facts.AppSettingsExists)
        {
            return InstallationValidationResult.Fail(InstallationCheck.ServiceFiles, ServiceFilesMessage);
        }

        if (facts.DevelopmentSettingsExist)
        {
            return InstallationValidationResult.Fail(InstallationCheck.DevelopmentSettings, DevelopmentSettingsMessage);
        }

        if (!facts.ConfigExists || !facts.SecretExists)
        {
            return InstallationValidationResult.Fail(InstallationCheck.RuntimeConfiguration, RuntimeConfigurationMessage);
        }

        if (!facts.ConfigAclRestricted || !facts.SecretAclRestricted)
        {
            return InstallationValidationResult.Fail(InstallationCheck.ConfigurationAcl, ConfigurationAclMessage);
        }

        if (!facts.LogDirectoryExists)
        {
            return InstallationValidationResult.Fail(InstallationCheck.InstallerLogs, InstallerLogsMessage);
        }

        if (!facts.DotNet10Present)
        {
            return InstallationValidationResult.Fail(InstallationCheck.DotNetRuntime, DotNetRuntimeMessage);
        }

        if (!facts.ServiceRegistered)
        {
            return InstallationValidationResult.Fail(InstallationCheck.ServiceRegistration, ServiceRegistrationMessage);
        }

        if (!facts.BinaryPathMatches)
        {
            return InstallationValidationResult.Fail(InstallationCheck.ServiceBinary, ServiceBinaryMessage);
        }

        if (!facts.DelayedAutoStart)
        {
            return InstallationValidationResult.Fail(InstallationCheck.DelayedAutoStart, DelayedAutoStartMessage);
        }

        if (!facts.UsesVirtualAccount)
        {
            return InstallationValidationResult.Fail(InstallationCheck.ServiceAccount, ServiceAccountMessage);
        }

        if (!facts.Running)
        {
            return InstallationValidationResult.Fail(InstallationCheck.ServiceRunning, ServiceRunningMessage);
        }

        if (!facts.ProcessImageUnderInstallFolder)
        {
            return InstallationValidationResult.Fail(InstallationCheck.ProcessImage, ProcessImageMessage);
        }

        if (!facts.RuntimeSqlVerified)
        {
            var message = string.IsNullOrWhiteSpace(facts.RuntimeSqlMessage)
                ? InstallationText.RuntimeSqlUnverified
                : InstallationText.WithoutSecrets(facts.RuntimeSqlMessage);
            return InstallationValidationResult.Fail(InstallationCheck.RuntimeSql, message);
        }

        return InstallationValidationResult.Ok();
    }
}
