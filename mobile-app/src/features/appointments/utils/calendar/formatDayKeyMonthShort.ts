import type { DayKey } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { toLocalDate } from "./toLocalDate";

/** e.g. "Aug" */
export function formatDayKeyMonthShort(dayKey: DayKey, locale?: string): string {
  return new Intl.DateTimeFormat(locale, { month: "short" }).format(
    toLocalDate(parseDayKey(dayKey)),
  );
}
