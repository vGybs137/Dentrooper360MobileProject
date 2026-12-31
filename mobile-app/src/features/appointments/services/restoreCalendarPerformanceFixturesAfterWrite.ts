import type { Database } from "@nozbe/watermelondb";

import type { Appointment } from "@/core/database";

import { buildSyncedCalendarPerformanceRaw } from "../utils/buildSyncedCalendarPerformanceRaw";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import { selectCalendarPerformanceFixtureIdsToDestroy } from "../utils/selectCalendarPerformanceFixtureIdsToDestroy";

import { readCalendarPerformanceFixtureRegistry } from "./readCalendarPerformanceFixtureRegistry";

async function restoreUpdatedFixtures(
  database: Database,
  trackedIds: readonly string[],
): Promise<void> {
  const collection = database.get<Appointment>("appointments");
  const live = await collection.query().fetch();
  const dirty = live.filter(
    (record) =>
      trackedIds.includes(record.id) &&
      (record.syncStatus === "created" || record.syncStatus === "updated"),
  );
  if (dirty.length === 0) {
    return;
  }

  await database.write(async () => {
    for (const record of dirty) {
      const raw = buildSyncedCalendarPerformanceRaw(record);
      await record.destroyPermanently();
      await database.batch(collection.prepareCreateFromDirtyRaw(raw));
    }
  });
}

/**
 * After a local write, keep tracked fixtures out of the sync change set.
 * Edits are rewritten as `_status: synced`. Soft-deletes become permanent
 * local removals so they never enter `deleted`.
 */
export async function restoreCalendarPerformanceFixturesAfterWrite(
  database: Database,
  clinicId: string,
): Promise<void> {
  if (!isCalendarPerformanceBaselineEnabled()) {
    return;
  }

  const registry = await readCalendarPerformanceFixtureRegistry(clinicId);
  if (registry.ids.length === 0) {
    return;
  }

  const deletedIds = await database.adapter.getDeletedRecords("appointments");
  const deletedTracked = selectCalendarPerformanceFixtureIdsToDestroy(
    registry.ids,
    deletedIds,
  );
  if (deletedTracked.length > 0) {
    await database.adapter.destroyDeletedRecords(
      "appointments",
      deletedTracked,
    );
  }

  await restoreUpdatedFixtures(database, registry.ids);
}
