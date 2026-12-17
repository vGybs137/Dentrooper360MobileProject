using System.Text;
using System.Text.Json;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;

namespace Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Orchestration;

/// <summary>
/// Fills one first-sync HTTP body in dependency order. Callers add the next table only after the previous table is exhausted.
/// </summary>
public sealed class CoreFirstSyncRequestBatch
{
    private const int EnvelopeBytes = 512;

    private readonly int _maxRows;
    private readonly int _maxBytes;
    private readonly Dictionary<string, List<JsonElement>> _changes = new(StringComparer.OrdinalIgnoreCase);
    private int _bytes;

    public CoreFirstSyncRequestBatch()
        : this(SyncTableNames.CoreFirstSyncRowBudget, SyncTableNames.CoreFirstSyncByteBudget)
    {
    }

    public CoreFirstSyncRequestBatch(int maxRows, int maxBytes)
    {
        if (maxRows <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxRows));
        if (maxBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxBytes));

        _maxRows = maxRows;
        _maxBytes = maxBytes;
        _bytes = EnvelopeBytes;
    }

    public int RowCount { get; private set; }

    public bool HasRows => RowCount > 0;

    public string? LastTable { get; private set; }

    public bool TryAdd(string tableName, JsonElement row)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);

        int rowBytes = Encoding.UTF8.GetByteCount(row.GetRawText());
        bool newTable = !_changes.ContainsKey(tableName);
        int extra = rowBytes + (newTable ? Encoding.UTF8.GetByteCount(tableName) + 16 : 1);
        if (RowCount > 0 && (RowCount >= _maxRows || _bytes + extra > _maxBytes))
            return false;

        if (newTable)
            _changes[tableName] = [];

        _changes[tableName].Add(row);
        RowCount++;
        _bytes += extra;
        LastTable = tableName;
        return true;
    }

    public Dictionary<string, List<JsonElement>> CopyChanges() =>
        new(_changes, StringComparer.OrdinalIgnoreCase);
}
