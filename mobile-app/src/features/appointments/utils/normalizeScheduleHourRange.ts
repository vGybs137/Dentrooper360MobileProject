import type { ScheduleHourRange } from "./scheduleHours.types";

export function normalizeScheduleHourRange(
  startHour: number,
  endHour: number,
): ScheduleHourRange {
  const start = Math.max(0, Math.min(startHour, 23));
  const end = Math.max(start, Math.min(endHour, 23));
  return { startHour: start, endHour: end };
}
