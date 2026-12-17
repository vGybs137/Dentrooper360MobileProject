namespace Dentrooper360SyncService.Wizard.Provisioning.Permissions;

internal readonly record struct DatabaseGrant(string ClassName, string PermissionName, string SchemaName, string ObjectName, string ObjectType);
