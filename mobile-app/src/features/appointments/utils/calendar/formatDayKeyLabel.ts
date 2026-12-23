import type { DayKey } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { toLocalDate } from "./toLocalDate";

/** e.g. "Fri, Aug 21" */
export function formatDayKeyLabel(dayKey: DayKey, locale?: string): string {
  return new Intl.DateTimeFormat(locale, {
    weekday: "short",
    month: "short",
    day: "numeric",
  }).format(toLocalDate(parseDayKey(dayKey)));
}
