using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal sealed class OdbcDatabaseLister : IOdbcDatabaseLister
{
    public OdbcDatabaseListOutcome List(CoreDatabaseConfiguration configuration)
    {
        if (!OdbcDriver18.IsInstalled())
        {
            return OdbcDatabaseListOutcome.FromFailure(OdbcProbeOutcome.MissingDriver());
        }

        try
        {
            using var connection = new OdbcConnection(OdbcConnectionString.Build(configuration with { Database = "master" }));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT name
                FROM sys.databases
                WHERE HAS_DBACCESS(name) = 1
                  AND name <> N'tempdb'
                ORDER BY name
                """;
            var names = new List<string>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetString(0) is { Length: > 0 } name)
                {
                    names.Add(name);
                }
            }

            return OdbcDatabaseListOutcome.Success(names);
        }
        catch (OdbcException ex)
        {
            var error = ex.Errors.Count > 0 ? ex.Errors[0] : null;
            return OdbcDatabaseListOutcome.FromFailure(OdbcProbeOutcome.Failed(
                error?.SQLState,
                error?.NativeError ?? 0,
                OdbcSecret.Redact(ex.Message, configuration.Password)));
        }
        catch (Exception ex)
        {
            return OdbcDatabaseListOutcome.FromFailure(OdbcProbeOutcome.Failed(null, 0, OdbcSecret.Redact(ex.Message, configuration.Password)));
        }
    }
}
