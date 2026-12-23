import type { WeekdayIndex } from "./calendar";
import { DEFAULT_SCHEDULE_HOUR_RANGE } from "./scheduleHours.constants";
import type { ScheduleHourRange } from "./scheduleHours.types";

/**
 * Hours for a calendar day.
 * - No configured rows at all → defaults for every day
 * - Some rows configured → only weekdays present in the map (others closed / null)
 */
export function hoursForWeekday(
  hoursByWeekday: Partial<Record<WeekdayIndex, ScheduleHourRange>>,
  weekday: WeekdayIndex,
  hasConfiguredHours: boolean,
): ScheduleHourRange | null {
  if (!hasConfiguredHours) {
    return DEFAULT_SCHEDULE_HOUR_RANGE;
  }

  return hoursByWeekday[weekday] ?? null;
}
