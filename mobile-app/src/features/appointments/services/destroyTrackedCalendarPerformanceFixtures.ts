import type { Database } from "@nozbe/watermelondb";

import type { Appointment } from "@/core/database";

import { selectCalendarPerformanceFixtureIdsToDestroy } from "../utils/selectCalendarPerformanceFixtureIdsToDestroy";

/** Permanently remove tracked local-only fixture rows. Does not query by subject. */
export async function destroyTrackedCalendarPerformanceFixtures(
  database: Database,
  trackedIds: readonly string[],
): Promise<number> {
  const collection = database.get<Appointment>("appointments");
  const liveIds = await collection.query().fetchIds();
  const deletedIds = await database.adapter.getDeletedRecords("appointments");
  const liveTracked = selectCalendarPerformanceFixtureIdsToDestroy(
    trackedIds,
    liveIds,
  );
  const deletedTracked = selectCalendarPerformanceFixtureIdsToDestroy(
    trackedIds,
    deletedIds,
  );

  await database.write(async () => {
    for (const id of liveTracked) {
      const appointment = await collection.find(id);
      await appointment.destroyPermanently();
    }
  });

  if (deletedTracked.length > 0) {
    await database.adapter.destroyDeletedRecords(
      "appointments",
      deletedTracked,
    );
  }

  return liveTracked.length + deletedTracked.length;
}
