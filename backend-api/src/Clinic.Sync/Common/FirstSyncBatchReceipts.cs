using System.Collections.Concurrent;

namespace Clinic.Sync.Common;

/// <summary>
/// Remembers a first-sync batch that this process already committed.
/// A client timeout can resend the same batch id and receive the earlier result
/// instead of writing the rows again.
/// </summary>
public static class FirstSyncBatchReceipts
{
    private static readonly ConcurrentDictionary<Guid, FirstSyncBatchReceipt> Receipts = new();

    public static bool TryGet(Guid batchId, out FirstSyncBatchReceipt receipt) =>
        Receipts.TryGetValue(batchId, out receipt);

    public static void Remember(Guid batchId, int createdCount, int updatedCount) =>
        Receipts[batchId] = new FirstSyncBatchReceipt(createdCount, updatedCount);

    public readonly record struct FirstSyncBatchReceipt(int CreatedCount, int UpdatedCount);
}
