import type { CalendarDate, YearMonth } from "./calendar.types";

export function calendarDateFromYearMonthDay(
  yearMonth: YearMonth,
  day: number,
): CalendarDate {
  return {
    year: yearMonth.year,
    month: yearMonth.month,
    day,
  };
}
