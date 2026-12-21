import { minutesToY } from "./minutesToY";
import { MINUTES_PER_HOUR } from "./timeGrid.constants";

/** Maps absolute local minutes into a working-hours grid anchored at `startHour`. */
export function minutesToYInWorkingWindow(
  minutesFromMidnight: number,
  startHour: number,
  pxPerMinute: number,
  hourGap = 0,
): number {
  const windowStart = startHour * MINUTES_PER_HOUR;
  return minutesToY(minutesFromMidnight - windowStart, pxPerMinute, hourGap);
}
