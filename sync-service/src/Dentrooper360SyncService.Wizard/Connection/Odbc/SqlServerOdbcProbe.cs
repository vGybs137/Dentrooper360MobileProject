using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Odbc;

internal sealed class SqlServerOdbcProbe : IOdbcSqlProbe
{
    public bool IsDriverInstalled => OdbcDriver18.IsInstalled();

    public OdbcProbeOutcome Execute(CoreDatabaseConfiguration configuration)
    {
        if (!IsDriverInstalled)
        {
            return OdbcProbeOutcome.MissingDriver();
        }

        try
        {
            using var connection = new OdbcConnection(OdbcConnectionString.Build(configuration));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_NAME()";
            var name = command.ExecuteScalar() as string;
            return OdbcProbeOutcome.Success(name);
        }
        catch (OdbcException ex)
        {
            var error = ex.Errors.Count > 0 ? ex.Errors[0] : null;
            return OdbcProbeOutcome.Failed(error?.SQLState, error?.NativeError ?? 0, OdbcSecret.Redact(ex.Message, configuration.Password));
        }
        catch (Exception ex)
        {
            return OdbcProbeOutcome.Failed(null, 0, OdbcSecret.Redact(ex.Message, configuration.Password));
        }
    }
}
