using Dentrooper360SyncService.Sync.Orchestration;

namespace Dentrooper360SyncService.Sync.Scheduling;

public static class SyncIdleSchedule
{
    public static bool ShouldSkipAutomaticRound(DateTimeOffset? idleUntil, DateTimeOffset now) =>
        idleUntil is DateTimeOffset until && now < until;

    public static DateTimeOffset? NextIdleUntil(SyncRunResult result, DateTimeOffset now, TimeSpan backoff)
    {
        if (result.Status != SyncRunStatus.Succeeded)
            return null;

        if (result.FailedCount > 0)
            return null;

        if (result.CreatedCount > 0 || result.UpdatedCount > 0 || result.DeletedCount > 0)
            return null;

        return now + backoff;
    }
}
