import type { Database } from "@nozbe/watermelondb";

import type { Appointment } from "@/core/database";

import { selectCalendarPerformanceFixtureIdsToDestroy } from "../utils/selectCalendarPerformanceFixtureIdsToDestroy";

/** Permanently remove tracked local-only fixture rows. Does not query by subject. */
export async function destroyTrackedCalendarPerformanceFixtures(
  database: Database,
  trackedIds: readonly string[],
): Promise<number> {
  const existingIds = await database
    .get<Appointment>("appointments")
    .query()
    .fetchIds();
  const ids = selectCalendarPerformanceFixtureIdsToDestroy(
    trackedIds,
    existingIds,
  );

  await database.write(async () => {
    for (const id of ids) {
      const appointment = await database.get<Appointment>("appointments").find(id);
      await appointment.destroyPermanently();
    }
  });

  return ids.length;
}
