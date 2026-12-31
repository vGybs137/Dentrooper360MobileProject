import type { Database } from "@nozbe/watermelondb";
import { Q } from "@nozbe/watermelondb";

import type { Appointment, Location } from "@/core/database";

import { CALENDAR_PERFORMANCE_SUBJECT_PREFIX } from "../constants/calendarPerformance.constants";
import { resolveDefaultLocationId } from "../state/schedulePreferencesStore";
import { buildCalendarPerformanceFixture } from "../utils/buildCalendarPerformanceFixture";
import type { CalendarPerformanceDataset } from "../utils/calendarPerformance.types";
import type { DayKey } from "../utils/calendar";

import { createAppointmentRecord } from "./createAppointmentRecord";

export type SeedCalendarPerformanceFixtureInput = {
  database: Database;
  providerId: string;
  dataset: CalendarPerformanceDataset;
  anchorDayKey: DayKey;
};

async function deleteExistingFixtureRows(database: Database): Promise<void> {
  const existing = await database
    .get<Appointment>("appointments")
    .query(
      Q.where(
        "subject",
        Q.like(`${Q.sanitizeLikeString(CALENDAR_PERFORMANCE_SUBJECT_PREFIX)}%`),
      ),
    )
    .fetch();

  for (const appointment of existing) {
    await appointment.markAsDeleted();
  }
}

/**
 * Development-only local seed. Does not request sync.
 * Callers must keep this behind `__DEV__` and an isolated clinic.
 */
export async function seedCalendarPerformanceFixture({
  database,
  providerId,
  dataset,
  anchorDayKey,
}: SeedCalendarPerformanceFixtureInput): Promise<number> {
  if (!__DEV__) {
    throw new Error("Calendar performance fixtures are development-only.");
  }

  const locations = await database.get<Location>("locations").query().fetch();
  const locationId = resolveDefaultLocationId(locations.map((row) => row.id));
  if (!locationId) {
    throw new Error("Calendar performance seed requires a local location.");
  }

  const fixtures = buildCalendarPerformanceFixture(dataset, anchorDayKey);

  await database.write(async () => {
    await deleteExistingFixtureRows(database);
    for (const fixture of fixtures) {
      await createAppointmentRecord(database, {
        providerId,
        patientId: null,
        typeId: null,
        locationId,
        subject: fixture.subject,
        description: "Synthetic CAL-T-003 fixture. Do not use in production.",
        startTime: fixture.startTime,
        endTime: fixture.endTime,
      });
    }
  });

  return fixtures.length;
}
