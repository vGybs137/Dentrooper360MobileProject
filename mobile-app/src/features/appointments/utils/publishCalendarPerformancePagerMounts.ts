import type {
  CalendarPerformancePagerId,
  CalendarPerformancePagerMount,
} from "./calendarPerformance.types";

export function publishCalendarPerformancePagerMounts(
  pagerMounts: Partial<
    Record<CalendarPerformancePagerId, CalendarPerformancePagerMount>
  >,
  actualMountedPages: Partial<Record<CalendarPerformancePagerId, number>>,
): Partial<Record<CalendarPerformancePagerId, CalendarPerformancePagerMount>> {
  const next = { ...pagerMounts };
  for (const pagerId of Object.keys(
    actualMountedPages,
  ) as CalendarPerformancePagerId[]) {
    const current = next[pagerId];
    if (!current) {
      continue;
    }
    next[pagerId] = {
      ...current,
      actualMountedPages: actualMountedPages[pagerId] ?? 0,
    };
  }
  return next;
}
