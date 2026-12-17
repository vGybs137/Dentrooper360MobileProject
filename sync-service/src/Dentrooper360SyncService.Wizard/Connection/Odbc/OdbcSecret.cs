using System.Text.RegularExpressions;

namespace Dentrooper360SyncService.Wizard.Connection.Odbc;

internal static class OdbcSecret
{
    public static string Redact(string? text, string password)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        var redacted = string.IsNullOrEmpty(password)
            ? text
            : text.Replace(password, "[redacted]", StringComparison.Ordinal);
        return Regex.Replace(redacted, @"(?i)(PWD\s*=\s*)([^;]*)", "$1[redacted]");
    }
}
