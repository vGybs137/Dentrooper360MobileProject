import type { CalendarDate, WeekdayIndex } from "./calendar.types";
import { weekdayIndex } from "./weekdayIndex";

/**
 * Offset of `date`'s weekday within a week that starts on `weekStartsOn`.
 * Example: weekStartsOn=1 (Mon), Sunday → 6.
 */
export function weekdayOffset(
  date: CalendarDate,
  weekStartsOn: WeekdayIndex = 0,
): number {
  const day = weekdayIndex(date);
  return (day - weekStartsOn + 7) % 7;
}
