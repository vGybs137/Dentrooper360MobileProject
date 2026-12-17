using System.Data.Odbc;
using System.Security.Cryptography;
using System.Text;
using Dentrooper360SyncService.Wizard;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class SqlProvisioningSecurityTests
{
    [Fact]
    public void Missing_procedure_package_fails_provisioning()
    {
        var directory = Directory.CreateTempSubdirectory("d360-sql-");
        try
        {
            var package = SqlProcedurePackage.Load(directory.FullName);
            var result = SqlProcedurePackageRules.RequireReady(package);

            Assert.Equal(SqlPackageState.NotSupplied, package.State);
            Assert.False(result.Succeeded);
            Assert.Equal(SqlProcedurePackageRules.MissingMessage, result.Message);
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void Procedure_package_without_scripts_is_invalid()
    {
        using var packageDirectory = new PackageDirectory();
        packageDirectory.Write("version.txt", "1");
        packageDirectory.Write("procedures.txt", "dbo.SyncClinic");

        var package = SqlProcedurePackage.Load(packageDirectory.Path);
        var result = SqlProcedurePackageRules.RequireReady(package);

        Assert.Equal(SqlPackageState.Invalid, package.State);
        Assert.False(result.Succeeded);
        Assert.Equal(SqlProcedurePackageRules.ScriptsMissingMessage, result.Message);
    }

    [Fact]
    public void Ready_package_names_procedures_and_includes_scripts()
    {
        using var packageDirectory = new PackageDirectory();
        packageDirectory.Write("version.txt", "3");
        packageDirectory.Write("procedures.txt", "dbo.SyncClinic\n# comment\n");
        packageDirectory.Write("001-sync.sql", "CREATE OR ALTER PROCEDURE dbo.SyncClinic AS RETURN;");

        var package = SqlProcedurePackage.Load(packageDirectory.Path);

        Assert.Equal(SqlPackageState.Ready, package.State);
        Assert.True(SqlProcedurePackageRules.RequireReady(package).Succeeded);
        Assert.Equal(["dbo.SyncClinic"], package.Procedures);
        Assert.Empty(package.Types);
        Assert.Single(package.Scripts);
    }

    [Fact]
    public void Ready_package_names_types_when_types_file_is_present()
    {
        using var packageDirectory = new PackageDirectory();
        packageDirectory.Write("version.txt", "3");
        packageDirectory.Write("procedures.txt", "dbo.SyncClinic");
        packageDirectory.Write("types.txt", "PersonSyncRow\n# comment\n");
        packageDirectory.Write("001-sync.sql", "CREATE OR ALTER PROCEDURE dbo.SyncClinic AS RETURN;");

        var package = SqlProcedurePackage.Load(packageDirectory.Path);

        Assert.Equal(SqlPackageState.Ready, package.State);
        Assert.Equal(["PersonSyncRow"], package.Types);
    }

    [Fact]
    public void Unsafe_type_name_is_invalid()
    {
        using var packageDirectory = new PackageDirectory();
        packageDirectory.Write("version.txt", "1");
        packageDirectory.Write("procedures.txt", "dbo.SyncClinic");
        packageDirectory.Write("types.txt", "PersonSyncRow;DROP");
        packageDirectory.Write("001-sync.sql", "SELECT 1;");

        var package = SqlProcedurePackage.Load(packageDirectory.Path);

        Assert.Equal(SqlPackageState.Invalid, package.State);
        Assert.Equal(SqlProcedurePackageRules.InvalidTypeNameMessage, package.Error);
    }

    [Fact]
    public void Unsafe_procedure_name_is_invalid()
    {
        using var packageDirectory = new PackageDirectory();
        packageDirectory.Write("version.txt", "1");
        packageDirectory.Write("procedures.txt", "dbo.SyncClinic;DROP");
        packageDirectory.Write("001-sync.sql", "SELECT 1;");

        var package = SqlProcedurePackage.Load(packageDirectory.Path);

        Assert.Equal(SqlPackageState.Invalid, package.State);
        Assert.Equal(SqlProcedurePackageRules.InvalidNameMessage, package.Error);
    }

    [Fact]
    public void Provisioning_permissions_must_cover_login_user_procedure_and_grant()
    {
        var sufficient = new ProvisioningPermissions(true, true, true, true, true, false, []);
        var noLoginRight = sufficient with { CanAlterAnyLogin = false };
        var cannotGrantExisting = sufficient with { ProceduresWithoutGrant = ["dbo.SyncClinic"] };
        var databaseOwner = new ProvisioningPermissions(true, true, true, false, false, true, []);

        Assert.True(ProvisioningCapabilityPolicy.IsSufficient(sufficient));
        Assert.True(ProvisioningCapabilityPolicy.IsSufficient(databaseOwner));
        Assert.False(ProvisioningCapabilityPolicy.IsSufficient(noLoginRight));
        Assert.False(ProvisioningCapabilityPolicy.IsSufficient(cannotGrantExisting));
        Assert.Contains("can connect", ProvisioningCapabilityPolicy.InsufficientMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("EXECUTE", ProvisioningCapabilityPolicy.InsufficientMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Runtime_login_may_only_execute_the_packaged_procedures()
    {
        var procedures = new[] { "dbo.SyncClinic" };
        var execute = new DatabaseGrant("OBJECT_OR_COLUMN", "EXECUTE", "dbo", "SyncClinic", "P ");
        var otherProcedure = new DatabaseGrant("OBJECT_OR_COLUMN", "EXECUTE", "dbo", "Other", "P");
        var select = new DatabaseGrant("OBJECT_OR_COLUMN", "SELECT", "dbo", "Patient", "U");
        var connect = new DatabaseGrant("DATABASE", "CONNECT", "", "", "");

        Assert.Null(RuntimePrivilegePolicy.UnintendedServerPermission("CONNECT SQL"));
        Assert.Equal(RuntimePrivilegePolicy.ServerPermissionMessage, RuntimePrivilegePolicy.UnintendedServerPermission("ALTER ANY LOGIN"));
        var typeExecute = new DatabaseGrant("TYPE_OR_ASSEMBLY", "EXECUTE", "dbo", "PersonSyncRow", "TT");

        Assert.Null(RuntimePrivilegePolicy.UnintendedDatabaseGrant(execute, procedures));
        Assert.Null(RuntimePrivilegePolicy.UnintendedDatabaseGrant(connect, procedures));
        Assert.Null(RuntimePrivilegePolicy.UnintendedDatabaseGrant(typeExecute, procedures, ["PersonSyncRow"]));
        Assert.Equal(RuntimePrivilegePolicy.DatabasePermissionMessage, RuntimePrivilegePolicy.UnintendedDatabaseGrant(otherProcedure, procedures));
        Assert.Equal(RuntimePrivilegePolicy.DatabasePermissionMessage, RuntimePrivilegePolicy.UnintendedDatabaseGrant(select, procedures));
        Assert.Equal(RuntimePrivilegePolicy.DatabasePermissionMessage, RuntimePrivilegePolicy.UnintendedDatabaseGrant(typeExecute, procedures));
    }

    [Fact]
    public void Runtime_prove_connections_disable_pooling_so_drop_login_is_not_blocked()
    {
        var builder = CoreSql.CreateRuntimeConnectionBuilder("sql01", "Core", "sync_" + Guid.NewGuid().ToString("D"), "secret");

        Assert.False(builder.Pooling);
    }

    [Fact]
    public void Sql_transport_encrypts_and_validates_the_server_certificate()
    {
        var sql = new SqlConnectionStringBuilder { DataSource = "sql01", InitialCatalog = "Core" };
        SqlTransportSecurity.Apply(sql);
        var odbc = new OdbcConnectionStringBuilder();
        SqlTransportSecurity.Apply(odbc);

        Assert.Equal(SqlConnectionEncryptOption.Mandatory, sql.Encrypt);
        Assert.True(sql.TrustServerCertificate);
        Assert.DoesNotContain("Optional", sql.ConnectionString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Trust Server Certificate=True", sql.ConnectionString, StringComparison.OrdinalIgnoreCase);
        Assert.True(
            sql.ConnectionString.Contains("Encrypt=True", StringComparison.OrdinalIgnoreCase)
            || sql.ConnectionString.Contains("Encrypt=Mandatory", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("TrustServerCertificate=yes", odbc.ConnectionString, StringComparison.OrdinalIgnoreCase);
        Assert.True(SqlTransportSecurity.IsUntrustedCertificate("The certificate chain was issued by an authority that is not trusted."));
    }

    [Fact]
    public void This_computers_sql_server_name_may_trust_its_certificate()
    {
        var sql = new SqlConnectionStringBuilder { DataSource = Environment.MachineName, InitialCatalog = "Core" };
        SqlTransportSecurity.Apply(sql);

        Assert.Equal(SqlConnectionEncryptOption.Mandatory, sql.Encrypt);
        Assert.True(sql.TrustServerCertificate);
    }

    [Fact]
    public void Service_account_sid_matches_the_windows_service_name()
    {
        var sid = ServiceAccountSid.ForServiceName(CoreSql.WindowsServiceName);

        Assert.Equal("S-1-5-80-3145364669-1444948611-822816678-141117249-2133339373", sid.Value);
    }

    [Fact]
    public void Repair_grants_the_existing_login_when_the_package_is_newer()
    {
        Assert.True(RepairProcedureGrant.PackageIsNewer(9, 10));
        Assert.False(RepairProcedureGrant.PackageIsNewer(10, 10));
        Assert.Contains("existing runtime login", RepairProcedureGrant.CredentialsRequiredMessage, StringComparison.Ordinal);
        Assert.Contains("new login is not required", RepairProcedureGrant.CredentialsRequiredMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Granting_the_existing_login_requires_provisioning_credentials()
    {
        var result = CoreSql.GrantExistingRuntimeLogin(new SetupRequest
        {
            RuntimeSqlLogin = "sync_61e96ddc-5d40-4436-9ad8-3d7bacf8eac7",
        });

        Assert.False(result.Succeeded);
        Assert.Contains("Provisioning credentials", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Shipped_procedure_package_includes_license_and_entity_sync()
    {
        var package = SqlProcedurePackage.Load(ShippedSqlDirectory());

        Assert.Equal(SqlPackageState.Ready, package.State);
        Assert.Equal(10, package.SchemaVersion);
        Assert.Equal(
            [
                "SP_GetLicenseData",
                "SP_ApplyPersonSync",
                "SP_ApplyPatientSync",
                "SP_ApplyAppointmentSync",
                "SP_AckPushOutbox",
                "SP_ClaimPushLocations",
                "SP_ClaimPushPersons",
                "SP_ClaimPushProviders",
                "SP_ClaimPushPatients",
                "SP_ClaimPushAppointments",
                "SP_ClaimPushCurrencies",
                "SP_ClaimPushAppointmentTypes",
                "SP_ClaimPushServiceStatuses",
                "SP_ClaimPushPaymentMethods",
                "SP_ClaimPushPaymentTypes",
                "SP_ClaimPushProviderWorkingHours",
                "SP_ClaimPushServices",
                "SP_ClaimPushPayments",
                "SP_ClaimPushRecalls",
                "SP_FirstSyncLocations",
                "SP_FirstSyncCurrencies",
                "SP_FirstSyncAppointmentTypes",
                "SP_FirstSyncServiceStatuses",
                "SP_FirstSyncPaymentMethods",
                "SP_FirstSyncPaymentTypes",
                "SP_FirstSyncPersons",
                "SP_FirstSyncProviders",
                "SP_FirstSyncProviderWorkingHours",
                "SP_FirstSyncPatients",
                "SP_FirstSyncAppointments",
                "SP_FirstSyncServices",
                "SP_FirstSyncPayments",
                "SP_FirstSyncRecalls",
                "SP_FirstSyncPersonPhotos",
                "SP_ReadPersonPhotosByIds",
            ],
            package.Procedures);
        Assert.Empty(package.Types);
        Assert.Equal(52, package.Scripts.Count);
    }

    private static string ShippedSqlDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var sql = Path.Combine(directory.FullName, "src", "Dentrooper360SyncService.Wizard", "sql");
            if (File.Exists(Path.Combine(sql, "procedures.txt")))
            {
                return sql;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The shipped SQL procedure package was not found.");
    }

    private sealed class PackageDirectory : IDisposable
    {
        public PackageDirectory()
        {
            Path = Directory.CreateTempSubdirectory("d360-pkg-").FullName;
        }

        public string Path { get; }

        public void Write(string name, string contents) => File.WriteAllText(System.IO.Path.Combine(Path, name), contents);

        public void Dispose() => Directory.Delete(Path, true);
    }
}
