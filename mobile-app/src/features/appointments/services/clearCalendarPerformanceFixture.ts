import type { Database } from "@nozbe/watermelondb";
import { Q } from "@nozbe/watermelondb";

import type { Appointment } from "@/core/database";

import { CALENDAR_PERFORMANCE_SUBJECT_PREFIX } from "../constants/calendarPerformance.constants";

/** Development-only removal of CAL-T-003 fixture rows. Does not request sync. */
export async function clearCalendarPerformanceFixture(
  database: Database,
): Promise<number> {
  if (!__DEV__) {
    throw new Error("Calendar performance fixtures are development-only.");
  }

  const existing = await database
    .get<Appointment>("appointments")
    .query(
      Q.where(
        "subject",
        Q.like(`${Q.sanitizeLikeString(CALENDAR_PERFORMANCE_SUBJECT_PREFIX)}%`),
      ),
    )
    .fetch();

  await database.write(async () => {
    for (const appointment of existing) {
      await appointment.markAsDeleted();
    }
  });

  return existing.length;
}
