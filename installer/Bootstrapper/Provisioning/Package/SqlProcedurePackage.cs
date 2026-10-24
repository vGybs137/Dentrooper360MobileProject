using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning;

internal sealed class SqlProcedurePackage
{
    private SqlProcedurePackage(SqlPackageState state, string error, int schemaVersion, IReadOnlyList<string> procedures, IReadOnlyList<string> scripts)
    {
        State = state;
        Error = error;
        SchemaVersion = schemaVersion;
        Procedures = procedures;
        Scripts = scripts;
    }

    public SqlPackageState State { get; }

    public string Error { get; }

    public int SchemaVersion { get; }

    public IReadOnlyList<string> Procedures { get; }

    public IReadOnlyList<string> Scripts { get; }

    public static SqlProcedurePackage Load(string directory)
    {
        var versionPath = Path.Combine(directory, "version.txt");
        var proceduresPath = Path.Combine(directory, "procedures.txt");
        var versionExists = File.Exists(versionPath);
        var proceduresExist = File.Exists(proceduresPath);
        if (!versionExists && !proceduresExist)
        {
            return new SqlProcedurePackage(SqlPackageState.NotSupplied, SqlProcedurePackageRules.MissingMessage, 0, [], []);
        }

        if (!versionExists || !proceduresExist)
        {
            return new SqlProcedurePackage(
                SqlPackageState.Invalid,
                "The SQL procedure package is incomplete. version.txt and procedures.txt must both be present.",
                0,
                [],
                []);
        }

        if (!int.TryParse(File.ReadAllText(versionPath).Trim(), out var version))
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, "The SQL procedure package version is not a whole number.", 0, [], []);
        }

        var procedures = File.ReadAllLines(proceduresPath)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToArray();
        if (procedures.Length == 0)
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, "The SQL procedure package does not list any procedures.", 0, [], []);
        }

        if (procedures.Any(procedure => !SqlProcedureName.IsValid(procedure)))
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, SqlProcedurePackageRules.InvalidNameMessage, 0, [], []);
        }

        var scripts = Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*.sql").Order(StringComparer.OrdinalIgnoreCase).ToArray()
            : [];
        if (scripts.Length == 0)
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, SqlProcedurePackageRules.ScriptsMissingMessage, 0, [], []);
        }

        return new SqlProcedurePackage(SqlPackageState.Ready, "", version, procedures, scripts);
    }
}
