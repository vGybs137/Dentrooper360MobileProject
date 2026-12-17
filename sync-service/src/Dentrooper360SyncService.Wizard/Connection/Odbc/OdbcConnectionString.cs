using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Odbc;

internal static class OdbcConnectionString
{
    public static string Build(CoreDatabaseConfiguration configuration)
    {
        var builder = new OdbcConnectionStringBuilder
        {
            Driver = OdbcDriver18.Name,
        };
        builder["Server"] = configuration.Server;
        builder["Database"] = configuration.Database;
        builder["UID"] = configuration.Username;
        builder["PWD"] = configuration.Password;
        SqlTransportSecurity.Apply(builder);
        builder["Connect Timeout"] = "15";
        return builder.ConnectionString;
    }
}
