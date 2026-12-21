import { parseDayKey, weekdayIndex, type DayKey, type WeekdayIndex } from "./calendar";
import { hoursForWeekday } from "./hoursForWeekday";
import type { ScheduleHourRange } from "./scheduleHours.types";

export function hoursForDayKey(
  hoursByWeekday: Partial<Record<WeekdayIndex, ScheduleHourRange>>,
  dayKey: DayKey,
  hasConfiguredHours: boolean,
): ScheduleHourRange | null {
  return hoursForWeekday(
    hoursByWeekday,
    weekdayIndex(parseDayKey(dayKey)),
    hasConfiguredHours,
  );
}
