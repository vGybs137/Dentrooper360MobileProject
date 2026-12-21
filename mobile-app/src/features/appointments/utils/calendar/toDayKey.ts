import type { CalendarDate, DayKey } from "./calendar.types";
import { toCalendarDate } from "./toCalendarDate";

function pad2(n: number): string {
  return n < 10 ? `0${n}` : String(n);
}

export function toDayKey(date: CalendarDate | Date): DayKey {
  const d = date instanceof Date ? toCalendarDate(date) : date;
  return `${d.year}-${pad2(d.month + 1)}-${pad2(d.day)}`;
}
