import type { YearMonth } from "./calendar.types";

export function addMonths(yearMonth: YearMonth, delta: number): YearMonth {
  const cursor = new Date(yearMonth.year, yearMonth.month + delta, 1);
  return { year: cursor.getFullYear(), month: cursor.getMonth() };
}
