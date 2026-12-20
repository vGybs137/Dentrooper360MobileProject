/** Pages kept on either side of the visible page. 12 → 25 children, not 241. */
export const PAGER_WINDOW_RADIUS = 12;

/** Recenter once the selection is this close to either end of the window. */
export const PAGER_RECENTER_EDGE = 2;

/** Ignore stale native page events briefly after a recenter remount. */
export const PAGER_RECENTER_IGNORE_MS = 150;

export function pagerWindowLength(radius = PAGER_WINDOW_RADIUS): number {
  return radius * 2 + 1;
}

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

export function shouldIgnoreStalePagerSelection(
  pageIndex: number,
  centerIndex: number,
  now: number,
  ignoreNonCenterUntil: number,
): boolean {
  return now < ignoreNonCenterUntil && pageIndex !== centerIndex;
}
