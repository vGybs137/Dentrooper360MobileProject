import { semantic } from "@/design-system";
import { MONTH_VIEW_CELL_GAP } from "../constants/schedule.constants";
import { MONTH_GRID_ROWS } from "./calendar";
import { chipCapacityForEventsHeight } from "./chipCapacityForEventsHeight";
import { eventsAvailableHeightForCell } from "./eventsAvailableHeightForCell";
import { monthViewChromeHeight } from "./monthViewChromeHeight";
import type {
  EstimateMonthViewLayoutInput,
  MonthViewLayout,
} from "./monthViewLayout.types";
import { monthViewQuickAddHeight } from "./monthViewQuickAddHeight";
import { monthViewScreenBottomPadding } from "./monthViewScreenBottomPadding";
import { monthViewSheetSnapHeight } from "./monthViewSheetSnapHeight";

/**
 * First-frame geometry from window size and tokens.
 * `onLayout` may refine host/chrome/pager later without unmounting the grid.
 */
export function estimateMonthViewLayout({
  windowHeight,
  insets,
  bannerHeight = 0,
  tabBarInset = 80,
}: EstimateMonthViewLayoutInput): MonthViewLayout {
  const chromeHeight = monthViewChromeHeight();
  const quickAddHeight = monthViewQuickAddHeight();
  const screenChrome =
    insets.top +
    semantic.space.page +
    bannerHeight +
    monthViewScreenBottomPadding(insets, tabBarInset);

  const hostHeight = Math.max(
    0,
    windowHeight - screenChrome - quickAddHeight,
  );
  const pagerHeight = Math.max(0, hostHeight - chromeHeight);
  const weekHeight =
    pagerHeight > 0 ? pagerHeight / MONTH_GRID_ROWS : 0;
  const cellHeight = Math.max(
    0,
    (pagerHeight - MONTH_VIEW_CELL_GAP * (MONTH_GRID_ROWS - 1)) /
      MONTH_GRID_ROWS,
  );
  const eventsAvailableHeight = eventsAvailableHeightForCell(cellHeight);
  const chipCapacity = chipCapacityForEventsHeight(eventsAvailableHeight);
  const sheetSnapHeight = monthViewSheetSnapHeight(
    hostHeight,
    chromeHeight,
    pagerHeight,
  );

  return {
    chromeHeight,
    quickAddHeight,
    hostHeight,
    pagerHeight,
    weekHeight,
    cellHeight,
    eventsAvailableHeight,
    chipCapacity,
    sheetSnapHeight,
  };
}
