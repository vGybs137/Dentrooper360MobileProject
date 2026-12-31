import type { Database } from "@nozbe/watermelondb";
import { fetchLocalChanges } from "@nozbe/watermelondb/sync/impl";
import type { SyncTableChangeSet } from "@nozbe/watermelondb/sync";

const EMPTY_APPOINTMENT_CHANGE_SET: SyncTableChangeSet = {
  created: [],
  updated: [],
  deleted: [],
};

/**
 * Read the appointments slice of WatermelonDB's actual local sync change set.
 * This is the same pipeline `synchronize()` uses before `pushChanges`.
 */
export async function readCalendarPerformanceAppointmentChangeSet(
  database: Database,
): Promise<SyncTableChangeSet> {
  const localChanges = await fetchLocalChanges(database);
  const changes = localChanges.changes as Record<
    string,
    SyncTableChangeSet | undefined
  >;
  return changes.appointments ?? EMPTY_APPOINTMENT_CHANGE_SET;
}
