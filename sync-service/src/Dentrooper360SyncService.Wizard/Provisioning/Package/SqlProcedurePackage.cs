using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Package;

internal sealed class SqlProcedurePackage
{
    private SqlProcedurePackage(
        SqlPackageState state,
        string error,
        int schemaVersion,
        IReadOnlyList<string> procedures,
        IReadOnlyList<string> types,
        IReadOnlyList<string> scripts)
    {
        State = state;
        Error = error;
        SchemaVersion = schemaVersion;
        Procedures = procedures;
        Types = types;
        Scripts = scripts;
    }

    public SqlPackageState State { get; }

    public string Error { get; }

    public int SchemaVersion { get; }

    public IReadOnlyList<string> Procedures { get; }

    public IReadOnlyList<string> Types { get; }

    public IReadOnlyList<string> Scripts { get; }

    public static SqlProcedurePackage Load(string directory)
    {
        var versionPath = Path.Combine(directory, "version.txt");
        var proceduresPath = Path.Combine(directory, "procedures.txt");
        var typesPath = Path.Combine(directory, "types.txt");
        var versionExists = File.Exists(versionPath);
        var proceduresExist = File.Exists(proceduresPath);
        if (!versionExists && !proceduresExist)
        {
            return Invalid(SqlPackageState.NotSupplied, SqlProcedurePackageRules.MissingMessage);
        }

        if (!versionExists || !proceduresExist)
        {
            return Invalid(
                SqlPackageState.Invalid,
                "The SQL procedure package is incomplete. version.txt and procedures.txt must both be present.");
        }

        if (!int.TryParse(File.ReadAllText(versionPath).Trim(), out var version))
        {
            return Invalid(SqlPackageState.Invalid, "The SQL procedure package version is not a whole number.");
        }

        var procedures = ReadNames(proceduresPath);
        if (procedures.Length == 0)
        {
            return Invalid(SqlPackageState.Invalid, "The SQL procedure package does not list any procedures.");
        }

        if (procedures.Any(procedure => !SqlProcedureName.IsValid(procedure)))
        {
            return Invalid(SqlPackageState.Invalid, SqlProcedurePackageRules.InvalidNameMessage);
        }

        var types = File.Exists(typesPath) ? ReadNames(typesPath) : [];
        if (types.Any(type => !SqlProcedureName.IsValid(type)))
        {
            return Invalid(SqlPackageState.Invalid, SqlProcedurePackageRules.InvalidTypeNameMessage);
        }

        var scripts = Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*.sql").Order(StringComparer.OrdinalIgnoreCase).ToArray()
            : [];
        if (scripts.Length == 0)
        {
            return Invalid(SqlPackageState.Invalid, SqlProcedurePackageRules.ScriptsMissingMessage);
        }

        return new SqlProcedurePackage(SqlPackageState.Ready, "", version, procedures, types, scripts);
    }

    private static SqlProcedurePackage Invalid(SqlPackageState state, string error) =>
        new(state, error, 0, [], [], []);

    private static string[] ReadNames(string path) =>
        File.ReadAllLines(path)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToArray();
}
