using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning;

internal static class SqlTransportSecurity
{
    public const string CertificateMessage =
        "The SQL connection is encrypted, but the server certificate is not trusted by this computer. Install a trusted certificate for SQL Server.";

    public static void Apply(SqlConnectionStringBuilder builder)
    {
        builder.Encrypt = SqlConnectionEncryptOption.Mandatory;
        builder.TrustServerCertificate = IsLocalServer(builder.DataSource);
    }

    public static void Apply(OdbcConnectionStringBuilder builder)
    {
        builder["Encrypt"] = "Mandatory";
        var server = builder.TryGetValue("Server", out var value) ? Convert.ToString(value) : null;
        builder["TrustServerCertificate"] = IsLocalServer(server) ? "yes" : "no";
    }

    internal static bool IsLocalServer(string? dataSource)
    {
        if (string.IsNullOrWhiteSpace(dataSource))
        {
            return false;
        }

        var host = dataSource.Split('\\', ',', ';')[0].Trim().Trim('[', ']');
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals("(local)", StringComparison.OrdinalIgnoreCase)
            || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)
            || host == "."
            || host == "127.0.0.1"
            || host.Equals("::1", StringComparison.OrdinalIgnoreCase);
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
