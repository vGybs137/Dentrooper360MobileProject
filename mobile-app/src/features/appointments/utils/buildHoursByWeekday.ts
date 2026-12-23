import {
  WEEK_VIEW_DEFAULT_END_HOUR,
  WEEK_VIEW_DEFAULT_START_HOUR,
} from "../constants/schedule.constants";
import type { WeekdayIndex } from "./calendar";
import { normalizeProviderWeekday } from "./normalizeProviderWeekday";
import { normalizeScheduleHourRange } from "./normalizeScheduleHourRange";
import { parseScheduleHour } from "./parseScheduleHour";
import type {
  ProviderWorkingHoursRow,
  ScheduleHourRange,
} from "./scheduleHours.types";

/**
 * Builds per-weekday hour ranges from synced rows.
 * Multiple rows for the same weekday collapse to earliest start / latest end.
 */
export function buildHoursByWeekday(
  rows: readonly ProviderWorkingHoursRow[],
): Partial<Record<WeekdayIndex, ScheduleHourRange>> {
  const buckets = new Map<
    WeekdayIndex,
    { startHour: number; endHour: number }
  >();

  for (const row of rows) {
    const weekday = normalizeProviderWeekday(row.dayOfWeek);
    if (weekday == null) {
      continue;
    }

    const startHour = parseScheduleHour(
      row.startHour,
      WEEK_VIEW_DEFAULT_START_HOUR,
    );
    const endHour = parseScheduleHour(
      row.endHour,
      WEEK_VIEW_DEFAULT_END_HOUR,
    );
    const existing = buckets.get(weekday);
    if (!existing) {
      buckets.set(weekday, { startHour, endHour });
      continue;
    }

    existing.startHour = Math.min(existing.startHour, startHour);
    existing.endHour = Math.max(existing.endHour, endHour);
  }

  const result: Partial<Record<WeekdayIndex, ScheduleHourRange>> = {};
  for (const [weekday, range] of buckets) {
    result[weekday] = normalizeScheduleHourRange(
      range.startHour,
      range.endHour,
    );
  }
  return result;
}
