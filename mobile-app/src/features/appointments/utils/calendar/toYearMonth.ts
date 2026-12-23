import type { YearMonth } from "./calendar.types";

export function toYearMonth(date: Date): YearMonth {
  return {
    year: date.getFullYear(),
    month: date.getMonth(),
  };
}
