import type { CalendarDate } from "./calendar.types";
import { toCalendarDate } from "./toCalendarDate";
import { toLocalDate } from "./toLocalDate";

export function addDays(date: CalendarDate, delta: number): CalendarDate {
  const next = toLocalDate(date);
  next.setDate(next.getDate() + delta);
  return toCalendarDate(next);
}
