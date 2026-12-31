import type { CalendarPerformancePagerId } from "./calendarPerformance.types";

const actualMountedPages: Record<CalendarPerformancePagerId, number> = {
  month: 0,
  "month-week": 0,
  week: 0,
  day: 0,
};

/** Actual page-content mount counts, independent of calculated pager radius. */
export const calendarPerformancePagerMountTracker = {
  increment(pagerId: CalendarPerformancePagerId): void {
    actualMountedPages[pagerId] += 1;
  },
  decrement(pagerId: CalendarPerformancePagerId): void {
    actualMountedPages[pagerId] = Math.max(0, actualMountedPages[pagerId] - 1);
  },
  read(): Record<CalendarPerformancePagerId, number> {
    return { ...actualMountedPages };
  },
  reset(pagerId: CalendarPerformancePagerId): void {
    actualMountedPages[pagerId] = 0;
  },
};
