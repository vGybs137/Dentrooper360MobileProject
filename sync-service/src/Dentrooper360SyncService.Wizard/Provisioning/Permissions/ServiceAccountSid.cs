using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Permissions;

internal static class ServiceAccountSid
{
    public static SecurityIdentifier ForServiceName(string serviceName)
    {
        var hash = SHA1.HashData(Encoding.Unicode.GetBytes(serviceName.ToUpperInvariant()));
        var builder = new StringBuilder("S-1-5-80");
        for (var offset = 0; offset < 20; offset += 4)
        {
            builder.Append('-');
            builder.Append(BitConverter.ToUInt32(hash, offset).ToString(CultureInfo.InvariantCulture));
        }

        return new SecurityIdentifier(builder.ToString());
    }
}
