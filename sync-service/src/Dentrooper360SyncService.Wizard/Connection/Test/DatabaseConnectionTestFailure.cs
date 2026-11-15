using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection;

internal enum DatabaseConnectionTestFailure
{
    None,
    ServerUnreachable,
    DatabaseUnavailable,
    InvalidCredentials,
    DriverUnavailable,
    Unknown,
    CertificateNotTrusted,
}
