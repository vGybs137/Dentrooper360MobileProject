import { MONTH_VIEW_MAX_VISIBLE_EVENTS } from "../constants/schedule.constants";
import { chipCapacityForEventsHeight } from "./chipCapacityForEventsHeight";
import { monthViewChipRowHeight } from "./monthViewChipRowHeight";
import { monthViewOverflowRowHeight } from "./monthViewOverflowRowHeight";

/** How many chips to render for a day, leaving a `+N more` row when needed. */
export function visibleChipCount(
  availableHeight: number,
  eventCount: number,
): number {
  const maxBySpace = chipCapacityForEventsHeight(availableHeight);
  let visibleCount = Math.min(maxBySpace, eventCount);

  if (eventCount > visibleCount) {
    const chipRowHeight = Math.max(monthViewChipRowHeight(), 1);
    const maxWithOverflow = Math.max(
      0,
      Math.floor(
        (availableHeight - monthViewOverflowRowHeight()) / chipRowHeight,
      ),
    );
    visibleCount = Math.min(
      maxWithOverflow,
      Math.max(0, eventCount - 1),
      MONTH_VIEW_MAX_VISIBLE_EVENTS,
    );
  }

  return visibleCount;
}
