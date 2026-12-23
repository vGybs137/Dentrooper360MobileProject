import type { DayKey } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { weekdayIndex } from "./weekdayIndex";

/** Day view never shows Sundays (`WeekdayIndex` 0). */
export function isSundayDayKey(dayKey: DayKey): boolean {
  return weekdayIndex(parseDayKey(dayKey)) === 0;
}
