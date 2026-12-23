import type { WeekdayIndex } from "./calendar";
import { normalizeScheduleHourRange } from "./normalizeScheduleHourRange";
import { DEFAULT_SCHEDULE_HOUR_RANGE } from "./scheduleHours.constants";
import type { ScheduleHourRange } from "./scheduleHours.types";

/** Union of all configured weekday windows; defaults when none are configured. */
export function scheduleHoursEnvelope(
  hoursByWeekday: Partial<Record<WeekdayIndex, ScheduleHourRange>>,
): ScheduleHourRange {
  const ranges = Object.values(hoursByWeekday).filter(
    (range): range is ScheduleHourRange => range != null,
  );

  if (ranges.length === 0) {
    return DEFAULT_SCHEDULE_HOUR_RANGE;
  }

  let startHour = Number.POSITIVE_INFINITY;
  let endHour = Number.NEGATIVE_INFINITY;
  for (const range of ranges) {
    startHour = Math.min(startHour, range.startHour);
    endHour = Math.max(endHour, range.endHour);
  }

  return normalizeScheduleHourRange(startHour, endHour);
}
