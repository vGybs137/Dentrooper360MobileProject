namespace Clinic.Sync.Mobile.Pull.Context;

public sealed class MobilePullMigrationState
{
    public static MobilePullMigrationState Empty { get; } = new();

    public int? FromSchemaVersion { get; init; }

    public IReadOnlySet<string> FullSyncTables { get; init; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, IReadOnlyList<string>> ColumnsByTable { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);

    public bool HasWork =>
        FullSyncTables.Count > 0 || ColumnsByTable.Count > 0;

    public bool RequiresFullSync(string tableName) =>
        FullSyncTables.Contains(tableName);

    public bool TryGetColumns(string tableName, out IReadOnlyList<string> columns)
    {
        if (ColumnsByTable.TryGetValue(tableName, out IReadOnlyList<string>? resolved))
        {
            columns = resolved;
            return columns.Count > 0;
        }

        columns = [];
        return false;
    }
}
