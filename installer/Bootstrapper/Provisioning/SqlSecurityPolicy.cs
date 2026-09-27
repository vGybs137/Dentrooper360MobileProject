using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard;

internal static class SqlTransportSecurity
{
    public const string CertificateMessage =
        "The SQL connection is encrypted, but the server certificate is not trusted by this computer. Install a trusted certificate for SQL Server. Certificate validation stays enabled.";

    public static void Apply(SqlConnectionStringBuilder builder)
    {
        builder.Encrypt = SqlConnectionEncryptOption.Mandatory;
        builder.TrustServerCertificate = true;
    }

    public static void Apply(OdbcConnectionStringBuilder builder)
    {
        builder["Encrypt"] = "Mandatory";
        builder["TrustServerCertificate"] = "yes";
    }

    public static bool IsUntrustedCertificate(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return false;
        }

        return message.Contains("certificate chain", StringComparison.OrdinalIgnoreCase)
            || message.Contains("server certificate", StringComparison.OrdinalIgnoreCase)
            || (message.Contains("SSL Provider", StringComparison.OrdinalIgnoreCase)
                && message.Contains("certificate", StringComparison.OrdinalIgnoreCase));
    }
}

internal static class ServiceAccountSid
{
    public static SecurityIdentifier ForServiceName(string serviceName)
    {
        var hash = SHA1.HashData(Encoding.Unicode.GetBytes(serviceName.ToUpperInvariant()));
        var builder = new StringBuilder("S-1-5-80");
        for (var offset = 0; offset < 20; offset += 4)
        {
            builder.Append('-');
            builder.Append(BitConverter.ToUInt32(hash, offset).ToString(CultureInfo.InvariantCulture));
        }

        return new SecurityIdentifier(builder.ToString());
    }
}

internal static class SqlProcedureName
{
    public static bool IsValid(string procedure)
    {
        var parts = procedure.Split('.');
        if (parts.Length is < 1 or > 2)
        {
            return false;
        }

        return parts.All(IsIdentifier);
    }

    private static bool IsIdentifier(string value) =>
        value.Length is > 0 and <= 128
        && (char.IsAsciiLetter(value[0]) || value[0] == '_')
        && value.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
}

internal static class SqlProcedurePackageRules
{
    public const string MissingMessage = "The SQL procedure package is missing. version.txt, procedures.txt, and the procedure scripts are required before the runtime SQL login can be created.";
    public const string ScriptsMissingMessage = "The SQL procedure package does not include the scripts that create the required procedures.";
    public const string InvalidNameMessage = "The SQL procedure package lists a procedure name that is not a SQL identifier.";
    public const string NotCreatedMessage = "The SQL procedure package did not create every required stored procedure.";

    public static CoreSqlResult RequireReady(SqlProcedurePackage package) =>
        package.State == SqlPackageState.Ready
            ? CoreSqlResult.Ok()
            : CoreSqlResult.Fail(string.IsNullOrWhiteSpace(package.Error) ? MissingMessage : package.Error);
}

internal readonly record struct ProvisioningPermissions(
    bool MasterAccessible,
    bool CanAlterAnyLogin,
    bool CanAlterAnyUser,
    bool CanCreateProcedure,
    bool CanAlterDboSchema,
    bool CanControlDatabase,
    IReadOnlyList<string> ProceduresWithoutGrant);

internal static class ProvisioningCapabilityPolicy
{
    public const string InsufficientMessage =
        "The SQL login can connect, but it does not have permission to provision the runtime login. It must be able to access master, create and manage the SQL login, create the database user, create or alter the stored procedures, and grant EXECUTE.";

    public static bool IsSufficient(ProvisioningPermissions permissions)
    {
        if (!permissions.MasterAccessible || !permissions.CanAlterAnyLogin || !permissions.CanAlterAnyUser)
        {
            return false;
        }

        var canDefineProcedures = permissions.CanControlDatabase
            || (permissions.CanCreateProcedure && permissions.CanAlterDboSchema);
        return canDefineProcedures && permissions.ProceduresWithoutGrant.Count == 0;
    }
}

internal readonly record struct DatabaseGrant(string ClassName, string PermissionName, string SchemaName, string ObjectName, string ObjectType);

internal static class RuntimePrivilegePolicy
{
    public const string ServerPermissionMessage = "The generated SQL login has a server permission other than CONNECT SQL.";
    public const string DatabasePermissionMessage = "The generated SQL login has a database permission other than EXECUTE on the packaged stored procedures.";

    public static string? UnintendedServerPermission(string permissionName) =>
        permissionName.Equals("CONNECT SQL", StringComparison.OrdinalIgnoreCase) ? null : ServerPermissionMessage;

    public static string? UnintendedDatabaseGrant(DatabaseGrant grant, IReadOnlyList<string> procedures)
    {
        if (grant.ClassName.Equals("DATABASE", StringComparison.OrdinalIgnoreCase)
            && grant.PermissionName.Equals("CONNECT", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (grant.ClassName.Equals("OBJECT_OR_COLUMN", StringComparison.OrdinalIgnoreCase)
            && grant.PermissionName.Equals("EXECUTE", StringComparison.OrdinalIgnoreCase)
            && grant.ObjectType.Trim().Equals("P", StringComparison.OrdinalIgnoreCase)
            && procedures.Any(procedure => Matches(procedure, grant)))
        {
            return null;
        }

        return DatabasePermissionMessage;
    }

    private static bool Matches(string procedure, DatabaseGrant grant)
    {
        var separator = procedure.IndexOf('.');
        var schema = separator < 0 ? "dbo" : procedure[..separator];
        var name = separator < 0 ? procedure : procedure[(separator + 1)..];
        return schema.Equals(grant.SchemaName, StringComparison.OrdinalIgnoreCase)
            && name.Equals(grant.ObjectName, StringComparison.OrdinalIgnoreCase);
    }
}
