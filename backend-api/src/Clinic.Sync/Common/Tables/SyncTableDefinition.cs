namespace Clinic.Sync.Common.Tables;

public sealed record SyncTableDefinition(
    string TableName,
    int Order);
