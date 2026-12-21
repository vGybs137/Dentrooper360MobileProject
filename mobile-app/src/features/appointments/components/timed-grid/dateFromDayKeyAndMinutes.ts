import {
  MINUTES_PER_HOUR,
  parseDayKey,
  toLocalDate,
  type DayKey,
} from "../../utils/calendar";

export function dateFromDayKeyAndMinutes(
  dayKey: DayKey,
  minutes: number,
): Date {
  const date = toLocalDate(parseDayKey(dayKey));
  date.setHours(
    Math.floor(minutes / MINUTES_PER_HOUR),
    minutes % MINUTES_PER_HOUR,
    0,
    0,
  );
  return date;
}
