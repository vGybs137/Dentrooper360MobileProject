import type { DayKey } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { toLocalDate } from "./toLocalDate";

/** e.g. { day: "16", weekday: "Sunday" } */
export function formatDayKeyDayWeekdayParts(
  dayKey: DayKey,
  locale?: string,
): { day: string; weekday: string } {
  const date = toLocalDate(parseDayKey(dayKey));
  return {
    day: new Intl.DateTimeFormat(locale, { day: "numeric" }).format(date),
    weekday: new Intl.DateTimeFormat(locale, { weekday: "long" }).format(date),
  };
}
