import type { DayKey } from "./calendar.types";
import { formatDayKeyDayWeekdayParts } from "./formatDayKeyDayWeekdayParts";

/** e.g. "16 Sunday" */
export function formatDayKeyDayWeekdayLabel(
  dayKey: DayKey,
  locale?: string,
): string {
  const { day, weekday } = formatDayKeyDayWeekdayParts(dayKey, locale);
  return `${day} ${weekday}`;
}
