namespace Clinic.Sync.Mobile.Push;

public sealed class MobilePushConflictException(string tableName, string id)
    : Exception($"Server has a newer version of {tableName} record '{id}' than last_pulled_at allows.")
{
    public string TableName { get; } = tableName;

    public string RecordId { get; } = id;
}
