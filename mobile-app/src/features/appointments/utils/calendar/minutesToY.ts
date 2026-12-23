import { MINUTES_PER_DAY, MINUTES_PER_HOUR } from "./timeGrid.constants";

/**
 * Maps minutes-from-midnight to Y offset in the timed grid.
 * `hourGap` is added once per completed hour (between hour rows).
 */
export function minutesToY(
  minutes: number,
  pxPerMinute: number,
  hourGap = 0,
): number {
  const clamped = Math.max(0, Math.min(minutes, MINUTES_PER_DAY));
  const fullHours = Math.floor(clamped / MINUTES_PER_HOUR);
  return fullHours * hourGap + clamped * pxPerMinute;
}
