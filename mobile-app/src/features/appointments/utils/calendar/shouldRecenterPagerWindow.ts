import { PAGER_RECENTER_EDGE } from "./pagerWindow.constants";

/**
 * True when `pageIndex` is within `edge` pages of either end.
 * Windows that are too small to leave a stable center never recenter.
 */
export function shouldRecenterPagerWindow(
  pageIndex: number,
  windowLength: number,
  edge = PAGER_RECENTER_EDGE,
): boolean {
  if (!Number.isInteger(pageIndex) || pageIndex < 0 || pageIndex >= windowLength) {
    return false;
  }

  if (windowLength <= edge * 2 + 1) {
    return false;
  }

  return pageIndex <= edge || pageIndex >= windowLength - 1 - edge;
}
