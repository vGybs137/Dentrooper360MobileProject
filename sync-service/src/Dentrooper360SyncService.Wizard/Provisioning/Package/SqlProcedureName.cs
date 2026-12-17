using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Package;

internal static class SqlProcedureName
{
    public static bool IsValid(string procedure)
    {
        var parts = procedure.Split('.');
        if (parts.Length is < 1 or > 2)
        {
            return false;
        }

        return parts.All(IsIdentifier);
    }

    private static bool IsIdentifier(string value) =>
        value.Length is > 0 and <= 128
        && (char.IsAsciiLetter(value[0]) || value[0] == '_')
        && value.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
}
