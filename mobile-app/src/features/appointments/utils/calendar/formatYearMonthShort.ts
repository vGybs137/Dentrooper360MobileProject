import type { YearMonth } from "./calendar.types";
import { startOfMonth } from "./startOfMonth";
import { toDayKey } from "./toDayKey";
import { formatDayKeyMonthShort } from "./formatDayKeyMonthShort";

/** e.g. "Aug" — short month label for a calendar month. */
export function formatYearMonthShort(
  yearMonth: YearMonth,
  locale?: string,
): string {
  return formatDayKeyMonthShort(toDayKey(startOfMonth(yearMonth)), locale);
}
