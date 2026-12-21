import type { CalendarDate } from "./calendar.types";

/** Local calendar parts from a Date (ignores time-of-day for identity). */
export function toCalendarDate(date: Date): CalendarDate {
  return {
    year: date.getFullYear(),
    month: date.getMonth(),
    day: date.getDate(),
  };
}
