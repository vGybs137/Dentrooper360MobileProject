import type { Database } from "@nozbe/watermelondb";

import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";

import { destroyTrackedCalendarPerformanceFixtures } from "./destroyTrackedCalendarPerformanceFixtures";
import { readCalendarPerformanceFixtureRegistry } from "./readCalendarPerformanceFixtureRegistry";
import { writeCalendarPerformanceFixtureRegistry } from "./writeCalendarPerformanceFixtureRegistry";

/** Remove only tracked CAL-T-003 fixture identities. Does not match by subject. */
export async function clearCalendarPerformanceFixture(
  database: Database,
  clinicId: string,
): Promise<number> {
  if (!isCalendarPerformanceBaselineEnabled()) {
    throw new Error("Calendar performance fixtures are measurement-only.");
  }

  const registry = await readCalendarPerformanceFixtureRegistry(clinicId);
  const removed = await destroyTrackedCalendarPerformanceFixtures(
    database,
    registry.ids,
  );
  await writeCalendarPerformanceFixtureRegistry({
    clinicId,
    dataset: null,
    ids: [],
  });
  return removed;
}
