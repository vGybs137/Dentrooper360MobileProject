import { minutesToY } from "./minutesToY";

/** Accurate block height when `hourGap` inserts space between hour rows. */
export function minutesSpanToHeight(
  startMinutes: number,
  endMinutes: number,
  pxPerMinute: number,
  hourGap = 0,
): number {
  return Math.max(
    0,
    minutesToY(endMinutes, pxPerMinute, hourGap) -
      minutesToY(startMinutes, pxPerMinute, hourGap),
  );
}
