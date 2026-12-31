import {
  getInfoAsync,
  readAsStringAsync,
} from "expo-file-system/legacy";

import { parseCalendarPerformanceFixtureRegistry } from "../utils/parseCalendarPerformanceFixtureRegistry";
import type { CalendarPerformanceFixtureRegistry } from "../utils/calendarPerformance.types";

import { calendarPerformanceFixtureRegistryUri } from "./calendarPerformanceFixtureRegistryUri";

export async function readCalendarPerformanceFixtureRegistry(
  clinicId: string,
): Promise<CalendarPerformanceFixtureRegistry> {
  const uri = calendarPerformanceFixtureRegistryUri(clinicId);
  const info = await getInfoAsync(uri);
  if (!info.exists) {
    return { clinicId, dataset: null, ids: [] };
  }

  return parseCalendarPerformanceFixtureRegistry(
    await readAsStringAsync(uri),
    clinicId,
  );
}
