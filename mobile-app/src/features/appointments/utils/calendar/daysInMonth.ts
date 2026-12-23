import type { YearMonth } from "./calendar.types";

export function daysInMonth(yearMonth: YearMonth): number {
  return new Date(yearMonth.year, yearMonth.month + 1, 0).getDate();
}
