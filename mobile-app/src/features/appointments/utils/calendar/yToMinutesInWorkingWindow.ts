import { MINUTES_PER_HOUR } from "./timeGrid.constants";
import { yToMinutes } from "./yToMinutes";

/** Inverse of `minutesToYInWorkingWindow` for grid hit-testing. */
export function yToMinutesInWorkingWindow(
  y: number,
  startHour: number,
  pxPerMinute: number,
  hourGap = 0,
): number {
  const windowStart = startHour * MINUTES_PER_HOUR;
  return windowStart + yToMinutes(y, pxPerMinute, hourGap);
}
