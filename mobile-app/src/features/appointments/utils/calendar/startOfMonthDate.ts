import type { YearMonth } from "./calendar.types";

/** Local midnight at the first day of the month. */
export function startOfMonthDate(yearMonth: YearMonth): Date {
  return new Date(yearMonth.year, yearMonth.month, 1);
}
