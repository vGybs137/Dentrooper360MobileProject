using Clinic.Contracts.Sync.Common;

namespace Clinic.Sync.Common.Records;

public static class SyncChangeCounter
{
    public static int Count(Dictionary<string, SyncTableChanges>? changes)
    {
        if (changes is null)
            return 0;

        var count = 0;
        foreach (SyncTableChanges table in changes.Values)
        {
            if (table is null)
                continue;

            count += table.Created?.Count ?? 0;
            count += table.Updated?.Count ?? 0;
            count += table.Deleted?.Count ?? 0;
        }

        return count;
    }
}
