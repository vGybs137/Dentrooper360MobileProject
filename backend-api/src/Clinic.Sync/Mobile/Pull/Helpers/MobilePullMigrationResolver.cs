using Clinic.Contracts.Sync.Mobile.Pull;
using System.Text.Json;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Context;

namespace Clinic.Sync.Mobile.Pull.Helpers;

public static class MobilePullMigrationResolver
{
    public static MobilePullMigrationState Resolve(JsonElement? migration, int? schemaVersion)
    {
        if (migration is null ||
            migration.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return MobilePullMigrationState.Empty;

        MobilePullMigrationPayload? payload;

        try
        {
            payload = migration.Value.Deserialize<MobilePullMigrationPayload>();
        }
        catch (JsonException)
        {
            return MobilePullMigrationState.Empty;
        }

        if (payload is null)
            return MobilePullMigrationState.Empty;

        HashSet<string> fullSyncTables = new(StringComparer.OrdinalIgnoreCase);

        foreach (string table in payload.Tables)
        {
            if (MobileSyncTableNames.IsSupported(table))
                fullSyncTables.Add(table);
        }

        Dictionary<string, IReadOnlyList<string>> columnsByTable =
            new(StringComparer.OrdinalIgnoreCase);

        foreach (MobilePullMigrationColumnPayload entry in payload.Columns)
        {
            if (string.IsNullOrWhiteSpace(entry.Table) ||
                !MobileSyncTableNames.IsSupported(entry.Table))
                continue;

            IReadOnlyList<string> columns = MobileSyncColumnNames.FilterSupported(
                entry.Table,
                entry.Columns);

            if (columns.Count == 0)
                continue;

            if (columnsByTable.TryGetValue(entry.Table, out IReadOnlyList<string>? existing))
            {
                columnsByTable[entry.Table] = [.. existing.Concat(columns).Distinct(StringComparer.OrdinalIgnoreCase)];
                continue;
            }

            columnsByTable[entry.Table] = columns;
        }

        if (fullSyncTables.Count == 0 && columnsByTable.Count == 0)
            return MobilePullMigrationState.Empty;

        return new MobilePullMigrationState
        {
            FromSchemaVersion = payload.From,
            FullSyncTables = fullSyncTables,
            ColumnsByTable = columnsByTable
        };
    }
}
