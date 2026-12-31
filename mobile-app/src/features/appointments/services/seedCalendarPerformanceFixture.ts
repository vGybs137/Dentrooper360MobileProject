import type { Database } from "@nozbe/watermelondb";

import type { Appointment, Location } from "@/core/database";
import { generateGuid } from "@/shared";

import { resolveDefaultLocationId } from "../state/schedulePreferencesStore";
import { buildCalendarPerformanceFixture } from "../utils/buildCalendarPerformanceFixture";
import { buildLocalOnlyCalendarPerformanceRaw } from "../utils/buildLocalOnlyCalendarPerformanceRaw";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import type {
  CalendarPerformanceDataset,
  CalendarPerformanceFixtureOptions,
} from "../utils/calendarPerformance.types";
import type { DayKey } from "../utils/calendar";

import { assertCalendarPerformanceClinicIsolation } from "./assertCalendarPerformanceClinicIsolation";
import { destroyTrackedCalendarPerformanceFixtures } from "./destroyTrackedCalendarPerformanceFixtures";
import { writeCalendarPerformanceFixtureRegistry } from "./writeCalendarPerformanceFixtureRegistry";

export type SeedCalendarPerformanceFixtureInput = {
  database: Database;
  clinicId: string;
  providerId: string;
  dataset: CalendarPerformanceDataset;
  anchorDayKey: DayKey;
  isolatedClinicConfirmed: boolean;
  options?: CalendarPerformanceFixtureOptions;
};

/**
 * Measurement-only local seed.
 * Rows are inserted as `_status: synced`. The overlay write guard keeps later
 * edits and deletes out of the WatermelonDB sync change set.
 */
export async function seedCalendarPerformanceFixture({
  database,
  clinicId,
  providerId,
  dataset,
  anchorDayKey,
  isolatedClinicConfirmed,
  options,
}: SeedCalendarPerformanceFixtureInput): Promise<number> {
  if (!isCalendarPerformanceBaselineEnabled()) {
    throw new Error("Calendar performance fixtures are measurement-only.");
  }
  if (!isolatedClinicConfirmed) {
    throw new Error("Confirm an isolated clinic before seeding fixtures.");
  }

  const trackedIds = await assertCalendarPerformanceClinicIsolation(
    database,
    clinicId,
  );
  if (trackedIds.length > 0) {
    await destroyTrackedCalendarPerformanceFixtures(database, trackedIds);
  }

  const locations = await database.get<Location>("locations").query().fetch();
  const locationId = resolveDefaultLocationId(locations.map((row) => row.id));
  if (!locationId) {
    throw new Error("Calendar performance seed requires a local location.");
  }

  const fixtures = buildCalendarPerformanceFixture(
    dataset,
    anchorDayKey,
    options,
  );
  const collection = database.get<Appointment>("appointments");
  const ids: string[] = [];

  await database.write(async () => {
    const prepared = fixtures.map((fixture) => {
      const id = generateGuid();
      ids.push(id);
      return collection.prepareCreateFromDirtyRaw(
        buildLocalOnlyCalendarPerformanceRaw({
          id,
          providerId,
          locationId,
          fixture,
        }),
      );
    });
    await database.batch(...prepared);
  });

  await writeCalendarPerformanceFixtureRegistry({
    clinicId,
    dataset,
    ids,
  });

  return fixtures.length;
}
