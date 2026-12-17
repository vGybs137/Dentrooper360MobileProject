namespace Dentrooper360SyncService.Wizard.Connection.Test;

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
