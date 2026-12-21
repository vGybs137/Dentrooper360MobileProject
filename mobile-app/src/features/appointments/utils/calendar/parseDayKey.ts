import type { CalendarDate, DayKey } from "./calendar.types";

export function parseDayKey(dayKey: DayKey): CalendarDate {
  const [y, m, d] = dayKey.split("-").map(Number);
  return { year: y, month: m - 1, day: d };
}
