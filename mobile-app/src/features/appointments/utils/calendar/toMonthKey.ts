import type { MonthKey, YearMonth } from "./calendar.types";
import { toYearMonth } from "./toYearMonth";

function pad2(n: number): string {
  return n < 10 ? `0${n}` : String(n);
}

export function toMonthKey(yearMonth: YearMonth | Date): MonthKey {
  const ym = yearMonth instanceof Date ? toYearMonth(yearMonth) : yearMonth;
  return `${ym.year}-${pad2(ym.month + 1)}`;
}
