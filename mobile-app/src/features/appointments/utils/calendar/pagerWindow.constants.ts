/** Pages kept on either side of the visible page. 12 → 25 children, not 241. */
export const PAGER_WINDOW_RADIUS = 12;

/** Recenter once the selection is this close to either end of the window. */
export const PAGER_RECENTER_EDGE = 2;

/** Ignore stale native page events briefly after a recenter remount. */
export const PAGER_RECENTER_IGNORE_MS = 150;
