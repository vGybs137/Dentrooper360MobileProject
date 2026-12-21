import type { CalendarDate, YearMonth } from "./calendar.types";

export function startOfMonth(yearMonth: YearMonth): CalendarDate {
  return { year: yearMonth.year, month: yearMonth.month, day: 1 };
}
