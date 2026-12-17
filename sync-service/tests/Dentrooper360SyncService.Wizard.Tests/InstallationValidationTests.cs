using System.Security.AccessControl;
using System.Security.Principal;
using Dentrooper360SyncService.Wizard;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class InstallationValidationTests
{
    private const string Password = "8f4c6d9a-2e71-4a1b-9c32-123456789abc";
    private const string Login = "sync_" + Password;

    [Fact]
    public void Passing_facts_allow_success()
    {
        var result = InstallationRules.Evaluate(InstallationFacts.Passing());

        Assert.True(result.Succeeded);
        Assert.Null(result.FailedCheck);
    }

    [Fact]
    public void Missing_service_files_fail_before_later_checks()
    {
        var facts = InstallationFacts.Passing();
        facts = Copy(facts, executableExists: false, running: false, runtimeSqlVerified: false);

        var result = InstallationRules.Evaluate(facts);

        Assert.Equal(InstallationCheck.ServiceFiles, result.FailedCheck);
        Assert.Equal(InstallationRules.ServiceFilesMessage, result.Message);
    }

    [Fact]
    public void Development_settings_fail_validation()
    {
        var facts = Copy(InstallationFacts.Passing(), developmentSettingsExist: true);

        var result = InstallationRules.Evaluate(facts);

        Assert.Equal(InstallationCheck.DevelopmentSettings, result.FailedCheck);
        Assert.Equal(InstallationRules.DevelopmentSettingsMessage, result.Message);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Missing_config_or_secret_fails(bool configExists, bool secretExists)
    {
        var facts = Copy(InstallationFacts.Passing(), configExists: configExists, secretExists: secretExists);

        var result = InstallationRules.Evaluate(facts);

        Assert.Equal(InstallationCheck.RuntimeConfiguration, result.FailedCheck);
    }

    [Fact]
    public void Unrestricted_configuration_acl_fails()
    {
        var facts = Copy(InstallationFacts.Passing(), secretAclRestricted: false);

        var result = InstallationRules.Evaluate(facts);

        Assert.Equal(InstallationCheck.ConfigurationAcl, result.FailedCheck);
        Assert.Equal(InstallationRules.ConfigurationAclMessage, result.Message);
    }

    [Fact]
    public void Missing_log_directory_fails()
    {
        var result = InstallationRules.Evaluate(Copy(InstallationFacts.Passing(), logDirectoryExists: false));

        Assert.Equal(InstallationCheck.InstallerLogs, result.FailedCheck);
    }

    [Fact]
    public void Missing_dotnet_10_runtime_fails()
    {
        var result = InstallationRules.Evaluate(Copy(InstallationFacts.Passing(), dotNet10Present: false));

        Assert.Equal(InstallationCheck.DotNetRuntime, result.FailedCheck);
    }

    [Fact]
    public void Wrong_service_binary_fails()
    {
        var result = InstallationRules.Evaluate(Copy(InstallationFacts.Passing(), binaryPathMatches: false));

        Assert.Equal(InstallationCheck.ServiceBinary, result.FailedCheck);
    }

    [Fact]
    public void Service_that_is_not_delayed_auto_start_fails()
    {
        var result = InstallationRules.Evaluate(Copy(InstallationFacts.Passing(), delayedAutoStart: false));

        Assert.Equal(InstallationCheck.DelayedAutoStart, result.FailedCheck);
    }

    [Fact]
    public void Service_that_does_not_use_the_virtual_account_fails()
    {
        var result = InstallationRules.Evaluate(Copy(InstallationFacts.Passing(), usesVirtualAccount: false));

        Assert.Equal(InstallationCheck.ServiceAccount, result.FailedCheck);
    }

    [Fact]
    public void Service_that_does_not_start_fails()
    {
        var result = InstallationRules.Evaluate(Copy(InstallationFacts.Passing(), running: false));

        Assert.Equal(InstallationCheck.ServiceRunning, result.FailedCheck);
        Assert.Equal(InstallationRules.ServiceRunningMessage, result.Message);
    }

    [Fact]
    public void Process_outside_the_install_folder_fails()
    {
        var result = InstallationRules.Evaluate(Copy(InstallationFacts.Passing(), processImageUnderInstallFolder: false));

        Assert.Equal(InstallationCheck.ProcessImage, result.FailedCheck);
    }

    [Fact]
    public void Runtime_sql_failure_is_reported_without_the_login_or_password()
    {
        var facts = Copy(
            InstallationFacts.Passing(),
            runtimeSqlVerified: false,
            runtimeSqlMessage: $"Login failed for user '{Login}'. PWD={Password}");

        var result = InstallationValidator.Validate(new SetupRequest(), new FixedInspection(facts));

        Assert.Equal(InstallationCheck.RuntimeSql, result.FailedCheck);
        Assert.Equal(InstallationText.RuntimeSqlUnverified, result.Message);
        Assert.DoesNotContain(Password, result.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Login, result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Apply_failure_drops_the_login_and_leaves_msi_rollback_in_place()
    {
        var completion = FreshInstallCompletionPolicy.AfterApply(-1, InstallationValidationResult.Ok());

        Assert.False(completion.Succeeded);
        Assert.False(completion.RemoveInstalledService);
        Assert.True(completion.DropGeneratedLogin);
    }

    [Fact]
    public void Validation_failure_removes_the_service_and_the_generated_login()
    {
        var validation = InstallationValidationResult.Fail(InstallationCheck.ServiceRunning, InstallationRules.ServiceRunningMessage);

        var completion = FreshInstallCompletionPolicy.AfterApply(0, validation);

        Assert.False(completion.Succeeded);
        Assert.True(completion.RemoveInstalledService);
        Assert.True(completion.DropGeneratedLogin);
        Assert.Equal(InstallationRules.ServiceRunningMessage, completion.Message);
    }

    [Fact]
    public void Successful_validation_keeps_the_service_and_the_login()
    {
        var completion = FreshInstallCompletionPolicy.AfterApply(0, InstallationValidationResult.Ok());

        Assert.True(completion.Succeeded);
        Assert.False(completion.RemoveInstalledService);
        Assert.False(completion.DropGeneratedLogin);
    }

    [Fact]
    public void Quoted_service_image_path_matches_the_install_folder()
    {
        var folder = @"C:\Program Files\Dentrooper360\SyncService";
        var imagePath = $@"""{folder}\Dentrooper360SyncService.exe""";

        Assert.True(ServiceImagePath.MatchesInstalledExecutable(imagePath, folder));
        Assert.False(ServiceImagePath.MatchesInstalledExecutable($@"""C:\Other\Dentrooper360SyncService.exe""", folder));
    }

    [Fact]
    public void Process_image_must_stay_under_the_install_folder()
    {
        var folder = @"C:\Program Files\Dentrooper360\SyncService";

        Assert.True(ServiceImagePath.IsUnderInstallFolder(Path.Combine(folder, "Dentrooper360SyncService.exe"), folder));
        Assert.False(ServiceImagePath.IsUnderInstallFolder(@"C:\Program Files\Dentrooper360\SyncServiceOther\Dentrooper360SyncService.exe", folder));
    }

    [Fact]
    public void Configuration_acl_accepts_administrators_system_and_the_service_account()
    {
        var serviceSid = new SecurityIdentifier(WellKnownSidType.BuiltinGuestsSid, null);
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
        var allowed = new FileSystemAccessRule[]
        {
            new(administrators, FileSystemRights.FullControl, AccessControlType.Allow),
            new(system, FileSystemRights.FullControl, AccessControlType.Allow),
            new(serviceSid, FileSystemRights.ReadAndExecute, AccessControlType.Allow),
        };

        Assert.True(ConfigAcl.Matches(allowed, protectedFromInheritance: true, serviceSid));
        Assert.False(ConfigAcl.Matches(allowed, protectedFromInheritance: false, serviceSid));
        Assert.False(ConfigAcl.Matches(
            allowed.Append(new FileSystemAccessRule(users, FileSystemRights.Read, AccessControlType.Allow)).ToArray(),
            protectedFromInheritance: true,
            serviceSid));
    }

    [Fact]
    public void Configuration_acl_accepts_modify_for_the_service_account()
    {
        var serviceSid = new SecurityIdentifier(WellKnownSidType.BuiltinGuestsSid, null);
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var allowed = new FileSystemAccessRule[]
        {
            new(administrators, FileSystemRights.FullControl, AccessControlType.Allow),
            new(system, FileSystemRights.FullControl, AccessControlType.Allow),
            new(serviceSid, FileSystemRights.Modify, AccessControlType.Allow),
        };

        Assert.True(ConfigAcl.Matches(allowed, protectedFromInheritance: true, serviceSid));
    }

    private static InstallationFacts Copy(
        InstallationFacts facts,
        bool? executableExists = null,
        bool? developmentSettingsExist = null,
        bool? configExists = null,
        bool? secretExists = null,
        bool? secretAclRestricted = null,
        bool? logDirectoryExists = null,
        bool? dotNet10Present = null,
        bool? binaryPathMatches = null,
        bool? delayedAutoStart = null,
        bool? usesVirtualAccount = null,
        bool? running = null,
        bool? processImageUnderInstallFolder = null,
        bool? runtimeSqlVerified = null,
        string? runtimeSqlMessage = null) => new()
    {
        ExecutableExists = executableExists ?? facts.ExecutableExists,
        AppSettingsExists = facts.AppSettingsExists,
        DevelopmentSettingsExist = developmentSettingsExist ?? facts.DevelopmentSettingsExist,
        ConfigExists = configExists ?? facts.ConfigExists,
        SecretExists = secretExists ?? facts.SecretExists,
        ConfigAclRestricted = facts.ConfigAclRestricted,
        SecretAclRestricted = secretAclRestricted ?? facts.SecretAclRestricted,
        LogDirectoryExists = logDirectoryExists ?? facts.LogDirectoryExists,
        DotNet10Present = dotNet10Present ?? facts.DotNet10Present,
        ServiceRegistered = facts.ServiceRegistered,
        BinaryPathMatches = binaryPathMatches ?? facts.BinaryPathMatches,
        DelayedAutoStart = delayedAutoStart ?? facts.DelayedAutoStart,
        UsesVirtualAccount = usesVirtualAccount ?? facts.UsesVirtualAccount,
        Running = running ?? facts.Running,
        ProcessImageUnderInstallFolder = processImageUnderInstallFolder ?? facts.ProcessImageUnderInstallFolder,
        RuntimeSqlVerified = runtimeSqlVerified ?? facts.RuntimeSqlVerified,
        RuntimeSqlMessage = runtimeSqlMessage ?? facts.RuntimeSqlMessage,
    };

    private sealed class FixedInspection(InstallationFacts facts) : IInstallationInspection
    {
        public InstallationFacts Inspect(SetupRequest request) => facts;
    }
}
