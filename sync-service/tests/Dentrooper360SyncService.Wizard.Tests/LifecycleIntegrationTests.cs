using System.Security.AccessControl;
using System.Security.Principal;
using Dentrooper360SyncService.Sync.Registry;
using Dentrooper360SyncService.Wizard;
using Xunit;
using Xunit.Abstractions;

namespace Dentrooper360SyncService.Wizard.Tests;

[Trait("Category", "Integration")]
public sealed class LifecycleIntegrationTests(ITestOutputHelper output)
{
    private const string ProgramDataRoot = @"C:\ProgramData\Dentrooper360";

    [Fact]
    public void Provisioning_does_not_write_a_secret_when_sql_is_unreachable_or_untrusted()
    {
        const string Password = "Lifecycle-Probe-Password";
        var secretPath = Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");
        var secretExisted = File.Exists(secretPath);
        var request = new SetupRequest
        {
            DeploymentMode = DeploymentMode.OnPremise,
            SqlServer = @".\SQLEXPRESS",
            DatabaseName = "master",
            ProvisioningUser = "installer_admin",
            ProvisioningPassword = Password,
        };

        var result = CoreSql.Provision(request);
        output.WriteLine($"SQLEXPRESS failure={result.Failure} message={result.Message}");

        Assert.False(result.Succeeded);
        Assert.True(
            result.Failure is CoreSqlTestFailure.CertificateNotTrusted or CoreSqlTestFailure.ServerUnreachable or CoreSqlTestFailure.InvalidCredentials,
            result.Message);
        Assert.False(request.LoginCreatedThisRun);
        Assert.False(request.RuntimeConfigWritten);
        Assert.DoesNotContain(Password, result.Message, StringComparison.Ordinal);
        Assert.Equal(secretExisted, File.Exists(secretPath));

        var unreachable = CoreSql.Provision(new SetupRequest
        {
            DeploymentMode = DeploymentMode.Cloud,
            SqlServer = "d360-missing.invalid",
            DatabaseName = "Core",
            ProvisioningUser = "installer_admin",
            ProvisioningPassword = Password,
        });
        output.WriteLine($"Unreachable failure={unreachable.Failure} message={unreachable.Message}");

        Assert.False(unreachable.Succeeded);
        Assert.Equal(CoreSqlTestFailure.ServerUnreachable, unreachable.Failure);
        Assert.False(unreachable.Message.Contains(Password, StringComparison.Ordinal));
        Assert.Equal(secretExisted, File.Exists(secretPath));
    }

    [Fact]
    public void ProgramData_secret_is_restricted_to_the_service_and_omits_the_provisioning_password()
    {
        var configPath = Path.Combine(CoreSql.ConfigDirectory, "service-config.json");
        var secretPath = Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");
        if (File.Exists(configPath) || File.Exists(secretPath))
        {
            throw new InvalidOperationException("ProgramData already has a runtime secret. Refusing to overwrite it.");
        }

        var rootExisted = Directory.Exists(ProgramDataRoot);
        var configDirectoryExisted = Directory.Exists(CoreSql.ConfigDirectory);
        const string ProvisioningPassword = "Provisioning-Password-Must-Not-Be-Stored";
        var runtimePassword = "runtime-" + Guid.NewGuid().ToString("N");
        var request = new SetupRequest
        {
            DeploymentMode = DeploymentMode.Cloud,
            SqlServer = "sql01",
            DatabaseName = "Core",
            ProvisioningUser = "installer_admin",
            ProvisioningPassword = ProvisioningPassword,
            RuntimeSqlLogin = "sync_" + Guid.NewGuid().ToString("D"),
        };

        try
        {
            RuntimeConfigStore.Save(request, runtimePassword, 1);
            var serviceSid = ServiceAccountSid.ForServiceName(CoreSql.WindowsServiceName);
            var security = new FileInfo(secretPath).GetAccessControl();
            var rules = security.GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();

            Assert.True(security.AreAccessRulesProtected);
            Assert.True(ConfigAcl.Matches(rules, security.AreAccessRulesProtected, serviceSid));
            Assert.DoesNotContain(rules, rule => rule.IdentityReference.Equals(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null)));
            Assert.DoesNotContain(rules, rule => rule.IdentityReference.Equals(new SecurityIdentifier(WellKnownSidType.WorldSid, null)));
            Assert.DoesNotContain(rules, rule => rule.IdentityReference.Equals(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null)));

            Assert.True(Directory.Exists(CoreSql.ServiceLogDirectory));
            var serviceLogRules = new DirectoryInfo(CoreSql.ServiceLogDirectory)
                .GetAccessControl()
                .GetAccessRules(true, false, typeof(SecurityIdentifier))
                .Cast<FileSystemAccessRule>()
                .ToArray();
            Assert.Contains(
                serviceLogRules,
                rule => rule.IdentityReference.Equals(serviceSid)
                    && rule.AccessControlType == AccessControlType.Allow
                    && rule.FileSystemRights.HasFlag(FileSystemRights.WriteData));

            var elevated = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
            if (!elevated)
            {
                Assert.Throws<UnauthorizedAccessException>(() => File.ReadAllBytes(secretPath));
            }

            GrantCurrentUser(CoreSql.ConfigDirectory, isDirectory: true);
            GrantCurrentUser(configPath, isDirectory: false);
            GrantCurrentUser(secretPath, isDirectory: false);

            var json = File.ReadAllText(configPath);
            Assert.DoesNotContain(ProvisioningPassword, json, StringComparison.Ordinal);
            Assert.DoesNotContain(runtimePassword, json, StringComparison.Ordinal);
            Assert.Equal(runtimePassword, RuntimeConfigStore.ReadRuntimePassword());
            request.ClearProvisioningPassword();
            Assert.Equal("", request.ProvisioningPassword);

            var tenantsDirectory = TenantLayout.TenantsDirectory(CoreSql.ConfigDirectory);
            var tenantsIndexPath = TenantLayout.TenantsIndexPath(CoreSql.ConfigDirectory);
            Assert.True(Directory.Exists(tenantsDirectory));
            Assert.True(File.Exists(tenantsIndexPath));
            Assert.Contains("\"tenants\":[]", File.ReadAllText(tenantsIndexPath).Replace(" ", ""), StringComparison.Ordinal);
        }
        finally
        {
            if (!configDirectoryExisted)
            {
                RemoveTree(CoreSql.ConfigDirectory);
            }
            else
            {
                GrantCurrentUser(CoreSql.ConfigDirectory, isDirectory: true);
                if (File.Exists(configPath))
                {
                    GrantCurrentUser(configPath, isDirectory: false);
                }

                if (File.Exists(secretPath))
                {
                    GrantCurrentUser(secretPath, isDirectory: false);
                }

                var tenantsDirectory = TenantLayout.TenantsDirectory(CoreSql.ConfigDirectory);
                var tenantsIndexPath = TenantLayout.TenantsIndexPath(CoreSql.ConfigDirectory);
                if (Directory.Exists(tenantsDirectory))
                {
                    GrantCurrentUser(tenantsDirectory, isDirectory: true);
                }

                if (File.Exists(tenantsIndexPath))
                {
                    GrantCurrentUser(tenantsIndexPath, isDirectory: false);
                }

                RuntimeConfigStore.DeleteRuntimeFiles();
                Assert.False(File.Exists(tenantsIndexPath));
                Assert.False(Directory.Exists(tenantsDirectory));
            }

            if (!rootExisted && Directory.Exists(ProgramDataRoot))
            {
                RemoveTree(ProgramDataRoot);
            }
        }
    }

    private static void RemoveTree(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        GrantCurrentUser(path, isDirectory: true);
        foreach (var directory in Directory.GetDirectories(path))
        {
            RemoveTree(directory);
        }

        foreach (var file in Directory.GetFiles(path))
        {
            GrantCurrentUser(file, isDirectory: false);
        }

        Directory.Delete(path, true);
    }

    private static void GrantCurrentUser(string path, bool isDirectory)
    {
        var user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("The current user has no SID.");
        if (isDirectory)
        {
            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(false, false);
            security.AddAccessRule(new FileSystemAccessRule(
                user,
                FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
            new DirectoryInfo(path).SetAccessControl(security);
            return;
        }

        var fileSecurity = new FileSecurity();
        fileSecurity.SetAccessRuleProtection(false, false);
        fileSecurity.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(fileSecurity);
    }
}
