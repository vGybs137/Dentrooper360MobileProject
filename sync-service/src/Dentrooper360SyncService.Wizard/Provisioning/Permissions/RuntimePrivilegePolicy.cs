using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Permissions;

internal static class RuntimePrivilegePolicy
{
    public const string ServerPermissionMessage = "The generated SQL login has a server permission other than CONNECT SQL.";
    public const string DatabasePermissionMessage = "The generated SQL login has a database permission other than EXECUTE on the packaged stored procedures.";

    public static string? UnintendedServerPermission(string permissionName) =>
        permissionName.Equals("CONNECT SQL", StringComparison.OrdinalIgnoreCase) ? null : ServerPermissionMessage;

    public static string? UnintendedDatabaseGrant(
        DatabaseGrant grant,
        IReadOnlyList<string> procedures,
        IReadOnlyList<string>? types = null)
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

        if (grant.ClassName.Equals("TYPE_OR_ASSEMBLY", StringComparison.OrdinalIgnoreCase)
            && grant.PermissionName.Equals("EXECUTE", StringComparison.OrdinalIgnoreCase)
            && types is not null
            && types.Any(type => Matches(type, grant)))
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
