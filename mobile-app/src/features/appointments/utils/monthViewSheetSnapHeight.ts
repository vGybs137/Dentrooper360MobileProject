import { MONTH_GRID_ROWS } from "./calendar";

/** Sheet height under the pinned week row. Zero until host and pager exist. */
export function monthViewSheetSnapHeight(
  hostHeight: number,
  chromeHeight: number,
  pagerHeight: number,
): number {
  if (hostHeight <= 0 || pagerHeight <= 0) return 0;
  const weekHeight = pagerHeight / MONTH_GRID_ROWS;
  return Math.max(0, Math.round(hostHeight - chromeHeight - weekHeight));
}
