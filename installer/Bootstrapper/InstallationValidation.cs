using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard;

internal enum InstallationCheck
{
    ServiceFiles,
    DevelopmentSettings,
    RuntimeConfiguration,
    ConfigurationAcl,
    InstallerLogs,
    DotNetRuntime,
    ServiceRegistration,
    ServiceBinary,
    DelayedAutoStart,
    ServiceAccount,
    ServiceRunning,
    ProcessImage,
    RuntimeSql,
}

internal readonly record struct InstallationValidationResult(bool Succeeded, InstallationCheck? FailedCheck, string Message)
{
    public static InstallationValidationResult Ok() => new(true, null, "");

    public static InstallationValidationResult Fail(InstallationCheck check, string message) => new(false, check, message);
}

internal sealed class InstallationFacts
{
    public bool ExecutableExists { get; init; }

    public bool AppSettingsExists { get; init; }

    public bool DevelopmentSettingsExist { get; init; }

    public bool ConfigExists { get; init; }

    public bool SecretExists { get; init; }

    public bool ConfigAclRestricted { get; init; }

    public bool SecretAclRestricted { get; init; }

    public bool LogDirectoryExists { get; init; }

    public bool DotNet10Present { get; init; }

    public bool ServiceRegistered { get; init; }

    public bool BinaryPathMatches { get; init; }

    public bool DelayedAutoStart { get; init; }

    public bool UsesVirtualAccount { get; init; }

    public bool Running { get; init; }

    public bool ProcessImageUnderInstallFolder { get; init; }

    public bool RuntimeSqlVerified { get; init; }

    public string RuntimeSqlMessage { get; init; } = "";

    public static InstallationFacts Passing() => new()
    {
        ExecutableExists = true,
        AppSettingsExists = true,
        ConfigExists = true,
        SecretExists = true,
        ConfigAclRestricted = true,
        SecretAclRestricted = true,
        LogDirectoryExists = true,
        DotNet10Present = true,
        ServiceRegistered = true,
        BinaryPathMatches = true,
        DelayedAutoStart = true,
        UsesVirtualAccount = true,
        Running = true,
        ProcessImageUnderInstallFolder = true,
        RuntimeSqlVerified = true,
    };
}

internal interface IInstallationInspection
{
    InstallationFacts Inspect(SetupRequest request);
}

internal static class InstallationText
{
    public const string RuntimeSqlUnverified = "The runtime SQL login could not be verified.";

    public static string WithoutSecrets(string message, params string[] secrets)
    {
        foreach (var secret in secrets)
        {
            if (secret.Length > 0 && message.Contains(secret, StringComparison.Ordinal))
            {
                return RuntimeSqlUnverified;
            }
        }

        if (message.Contains("PWD=", StringComparison.OrdinalIgnoreCase)
            || message.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            return RuntimeSqlUnverified;
        }

        return message;
    }
}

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

internal readonly record struct FreshInstallCompletion(bool Succeeded, bool RemoveInstalledService, bool DropGeneratedLogin, string Message);

internal static class FreshInstallCompletionPolicy
{
    public static FreshInstallCompletion AfterApply(int applyStatus, InstallationValidationResult validation)
    {
        if (applyStatus < 0)
        {
            return new FreshInstallCompletion(false, false, true, "Installation failed.");
        }

        if (!validation.Succeeded)
        {
            return new FreshInstallCompletion(false, true, true, validation.Message);
        }

        return new FreshInstallCompletion(true, false, false, "");
    }
}

internal static class InstallationValidator
{
    public static InstallationValidationResult Validate(SetupRequest request, IInstallationInspection? inspection = null, bool verifyRuntimeSql = true)
    {
        var facts = inspection is null
            ? new WindowsInstallationInspection(verifyRuntimeSql).Inspect(request)
            : inspection.Inspect(request);
        return InstallationRules.Evaluate(facts);
    }
}

internal static class ConfigAcl
{
    public static bool IsServiceRestricted(IReadOnlyCollection<FileSystemAccessRule> rules, bool protectedFromInheritance)
    {
        return TryGetServiceSid(out var serviceSid) && Matches(rules, protectedFromInheritance, serviceSid);
    }

    internal static bool Matches(IReadOnlyCollection<FileSystemAccessRule> rules, bool protectedFromInheritance, SecurityIdentifier serviceSid)
    {
        if (!protectedFromInheritance)
        {
            return false;
        }

        if (rules.Any(rule => rule.AccessControlType == AccessControlType.Deny))
        {
            return false;
        }

        var allow = rules.Where(rule => rule.AccessControlType == AccessControlType.Allow).ToArray();
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var allowed = new HashSet<SecurityIdentifier> { administrators, system, serviceSid };
        if (allow.Any(rule => rule.IdentityReference is not SecurityIdentifier sid || !allowed.Contains(sid)))
        {
            return false;
        }

        return HasRights(allow, administrators, FileSystemRights.FullControl)
            && HasRights(allow, system, FileSystemRights.FullControl)
            && HasRights(allow, serviceSid, FileSystemRights.ReadAndExecute);
    }

    internal static bool TryGetServiceSid(out SecurityIdentifier serviceSid)
    {
        try
        {
            serviceSid = (SecurityIdentifier)new NTAccount(CoreSql.WindowsServiceAccount).Translate(typeof(SecurityIdentifier));
            return true;
        }
        catch (IdentityNotMappedException)
        {
            serviceSid = null!;
            return false;
        }
    }

    private static bool HasRights(IEnumerable<FileSystemAccessRule> rules, SecurityIdentifier sid, FileSystemRights rights) =>
        rules.Any(rule => rule.IdentityReference.Equals(sid) && rule.FileSystemRights.HasFlag(rights));
}

internal static class ServiceImagePath
{
    public static string? ExtractExecutable(string imagePath)
    {
        var trimmed = imagePath.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.StartsWith('"'))
        {
            var end = trimmed.IndexOf('"', 1);
            return end > 1 ? trimmed[1..end] : null;
        }

        var space = trimmed.IndexOf(' ');
        return space < 0 ? trimmed : trimmed[..space];
    }

    public static bool MatchesInstalledExecutable(string imagePath, string installFolder)
    {
        var executable = ExtractExecutable(imagePath);
        if (string.IsNullOrWhiteSpace(executable))
        {
            return false;
        }

        var expected = Path.Combine(installFolder, "Dentrooper360SyncService.exe");
        return string.Equals(Path.GetFullPath(executable), Path.GetFullPath(expected), StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsUnderInstallFolder(string processImage, string installFolder)
    {
        var image = Path.GetFullPath(processImage);
        var root = Path.GetFullPath(installFolder);
        if (!root.EndsWith(Path.DirectorySeparatorChar))
        {
            root += Path.DirectorySeparatorChar;
        }

        return image.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }
}
