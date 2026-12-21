import { MINUTES_PER_DAY, MINUTES_PER_HOUR } from "./timeGrid.constants";

/** Inverse of `minutesToY` for hit-testing / snap (local minutes 0–1440). */
export function yToMinutes(
  y: number,
  pxPerMinute: number,
  hourGap = 0,
): number {
  if (pxPerMinute <= 0) return 0;

  if (hourGap <= 0) {
    return Math.max(0, Math.min(y / pxPerMinute, MINUTES_PER_DAY));
  }

  const hourBlock = MINUTES_PER_HOUR * pxPerMinute + hourGap;
  const fullHours = Math.max(0, Math.floor(y / hourBlock));
  const remainderY = y - fullHours * hourBlock;
  const remainderMinutes = remainderY / pxPerMinute;
  return Math.max(
    0,
    Math.min(fullHours * MINUTES_PER_HOUR + remainderMinutes, MINUTES_PER_DAY),
  );
}
