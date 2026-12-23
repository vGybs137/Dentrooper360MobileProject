import type { YearMonth } from "./calendar.types";

/** Local midnight at the first day of the following month (exclusive end). */
export function startOfNextMonthDate(yearMonth: YearMonth): Date {
  return new Date(yearMonth.year, yearMonth.month + 1, 1);
}
