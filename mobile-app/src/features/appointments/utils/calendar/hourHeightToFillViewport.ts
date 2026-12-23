import { hourRowCount } from "./hourRowCount";

/**
 * Hour row height so the working-hours grid fills `viewportHeight` with optional
 * scroll room. Never shrinks below `minHourHeight` (long days keep scrolling).
 */
export function hourHeightToFillViewport({
  startHour,
  endHour,
  viewportHeight,
  hourGap = 0,
  gridEdgeInset = 0,
  minHourHeight,
  scrollExtra = 0,
}: {
  startHour: number;
  endHour: number;
  viewportHeight: number;
  hourGap?: number;
  gridEdgeInset?: number;
  minHourHeight: number;
  scrollExtra?: number;
}): number {
  const rows = hourRowCount(startHour, endHour);
  if (rows <= 0 || viewportHeight <= 0) {
    return minHourHeight;
  }

  const targetContentHeight = viewportHeight + Math.max(0, scrollExtra);
  const availableForRows = targetContentHeight - gridEdgeInset * 2;
  const computed = availableForRows / rows - hourGap;
  return Math.max(minHourHeight, computed);
}
