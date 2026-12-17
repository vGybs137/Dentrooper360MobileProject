using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Sql;

internal static class SqlTransportSecurity
{
    public const string CertificateMessage =
        "The SQL connection is encrypted, but the server certificate is not trusted by this computer. Install a trusted certificate for SQL Server.";

    public static void Apply(SqlConnectionStringBuilder builder)
    {
        builder.Encrypt = SqlConnectionEncryptOption.Mandatory;
        // Temporary: trust any entered SQL Server so setup can connect before a
        // trusted certificate is installed on this computer. Encryption stays on.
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
