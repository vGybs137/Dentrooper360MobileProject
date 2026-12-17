using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Package;

internal static class SqlProcedurePackageRules
{
    public const string MissingMessage = "The SQL procedure package is missing. version.txt, procedures.txt, and the procedure scripts are required before the runtime SQL login can be created.";
    public const string ScriptsMissingMessage = "The SQL procedure package does not include the scripts that create the required procedures.";
    public const string InvalidNameMessage = "The SQL procedure package lists a procedure name that is not a SQL identifier.";
    public const string InvalidTypeNameMessage = "The SQL procedure package lists a type name that is not a SQL identifier.";
    public const string NotCreatedMessage = "The SQL procedure package did not create every required stored procedure.";
    public const string TypeNotCreatedMessage = "The SQL procedure package did not create every required table type.";

    public static CoreSqlResult RequireReady(SqlProcedurePackage package) =>
        package.State == SqlPackageState.Ready
            ? CoreSqlResult.Ok()
            : CoreSqlResult.Fail(string.IsNullOrWhiteSpace(package.Error) ? MissingMessage : package.Error);
}
