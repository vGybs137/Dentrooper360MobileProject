import dayjs from "dayjs";

import type { HourFormat } from "../state/schedulePreferencesStore";
import { MINUTES_PER_HOUR } from "./calendar";
import type { DayFreeInterval } from "./dayFreeHours.types";
import { dayjsTimePattern } from "./dayjsTimePattern";

function dateFromDayStartMinutes(
  dayStartMs: number,
  minutes: number,
): Date {
  const date = new Date(dayStartMs);
  date.setHours(
    Math.floor(minutes / MINUTES_PER_HOUR),
    minutes % MINUTES_PER_HOUR,
    0,
    0,
  );
  return date;
}

export function formatDayFreeIntervalLabel(
  interval: DayFreeInterval,
  dayStartMs: number,
  hourFormat?: HourFormat,
): string {
  const pattern = dayjsTimePattern(hourFormat);
  const startLabel = dayjs(
    dateFromDayStartMinutes(dayStartMs, interval.startMinutes),
  ).format(pattern);
  const endLabel = dayjs(
    dateFromDayStartMinutes(dayStartMs, interval.endMinutes),
  ).format(pattern);

  return `${startLabel} – ${endLabel}`;
}
