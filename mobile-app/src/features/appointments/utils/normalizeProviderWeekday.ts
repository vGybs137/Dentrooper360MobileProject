import type { WeekdayIndex } from "./calendar";

/** `day_of_week` matches `Date#getDay` / `WeekdayIndex` (0 = Sunday … 6 = Saturday). */
export function normalizeProviderWeekday(dayOfWeek: number): WeekdayIndex | null {
  if (!Number.isFinite(dayOfWeek)) {
    return null;
  }

  const weekday = Math.trunc(dayOfWeek);
  if (weekday < 0 || weekday > 6) {
    return null;
  }

  return weekday as WeekdayIndex;
}
