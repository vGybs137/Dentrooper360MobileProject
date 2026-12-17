using System.Security.AccessControl;
using System.Security.Principal;

namespace Dentrooper360SyncService.Wizard.Validation.Inspection;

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
