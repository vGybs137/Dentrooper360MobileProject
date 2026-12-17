namespace Dentrooper360SyncService.Wizard.Provisioning.Sql;

internal readonly record struct SqlRollbackResult(bool LoginRemoved, bool LocalSecretRemoved);
