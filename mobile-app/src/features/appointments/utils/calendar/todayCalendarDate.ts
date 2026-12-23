import type { CalendarDate } from "./calendar.types";
import { toCalendarDate } from "./toCalendarDate";

export function todayCalendarDate(): CalendarDate {
  return toCalendarDate(new Date());
}
