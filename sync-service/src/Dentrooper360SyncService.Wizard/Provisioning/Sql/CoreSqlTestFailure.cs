namespace Dentrooper360SyncService.Wizard.Provisioning.Sql;

internal enum CoreSqlTestFailure
{
    None,
    ServerUnreachable,
    DatabaseUnavailable,
    InvalidCredentials,
    CertificateNotTrusted,
}
