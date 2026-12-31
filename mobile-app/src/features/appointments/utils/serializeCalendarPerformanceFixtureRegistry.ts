import type { CalendarPerformanceFixtureRegistry } from "./calendarPerformance.types";

export function serializeCalendarPerformanceFixtureRegistry(
  registry: CalendarPerformanceFixtureRegistry,
): string {
  return JSON.stringify({
    clinicId: registry.clinicId,
    dataset: registry.dataset,
    ids: registry.ids,
  });
}
