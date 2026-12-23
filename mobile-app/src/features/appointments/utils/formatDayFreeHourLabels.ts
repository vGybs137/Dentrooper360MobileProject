import type { HourFormat } from "../state/schedulePreferencesStore";
import type { DayFreeInterval } from "./dayFreeHours.types";
import { formatDayFreeIntervalLabel } from "./formatDayFreeIntervalLabel";

export function formatDayFreeHourLabels(
  intervals: readonly DayFreeInterval[],
  dayStartMs: number,
  hourFormat?: HourFormat,
): string[] {
  return intervals.map((interval) =>
    formatDayFreeIntervalLabel(interval, dayStartMs, hourFormat),
  );
}
