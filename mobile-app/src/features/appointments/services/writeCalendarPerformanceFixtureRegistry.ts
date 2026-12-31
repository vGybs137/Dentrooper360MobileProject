import { writeAsStringAsync } from "expo-file-system/legacy";

import { serializeCalendarPerformanceFixtureRegistry } from "../utils/serializeCalendarPerformanceFixtureRegistry";
import type { CalendarPerformanceFixtureRegistry } from "../utils/calendarPerformance.types";

import { calendarPerformanceFixtureRegistryUri } from "./calendarPerformanceFixtureRegistryUri";

export async function writeCalendarPerformanceFixtureRegistry(
  registry: CalendarPerformanceFixtureRegistry,
): Promise<void> {
  await writeAsStringAsync(
    calendarPerformanceFixtureRegistryUri(registry.clinicId),
    serializeCalendarPerformanceFixtureRegistry(registry),
  );
}
