import type { DayKey } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { formatDayKeyMonthShort } from "./formatDayKeyMonthShort";

/** e.g. "Aug" or "Jul-Aug" when a week spans two months. */
export function formatWeekHeaderMonthLabel(
  weekStartKey: DayKey,
  weekEndKey: DayKey,
  locale?: string,
): string {
  const start = parseDayKey(weekStartKey);
  const end = parseDayKey(weekEndKey);

  if (start.year === end.year && start.month === end.month) {
    return formatDayKeyMonthShort(weekStartKey, locale);
  }

  const startMonth = formatDayKeyMonthShort(weekStartKey, locale);
  const endMonth = formatDayKeyMonthShort(weekEndKey, locale);
  return `${startMonth}-${endMonth}`;
}
