import { parseDayKey, type DayKey, type YearMonth } from "./calendar";

/** YearMonth for the calendar day identified by `dayKey`. */
export function yearMonthFromDayKey(dayKey: DayKey): YearMonth {
  const date = parseDayKey(dayKey);
  return { year: date.year, month: date.month };
}
