import type { CalendarDate } from "./calendar.types";

/** Local midnight for a calendar date. */
export function toLocalDate(date: CalendarDate): Date {
  return new Date(date.year, date.month, date.day);
}
