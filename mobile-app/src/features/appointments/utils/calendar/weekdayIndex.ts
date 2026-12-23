import type { CalendarDate, WeekdayIndex } from "./calendar.types";
import { toLocalDate } from "./toLocalDate";

export function weekdayIndex(date: CalendarDate): WeekdayIndex {
  return toLocalDate(date).getDay() as WeekdayIndex;
}
