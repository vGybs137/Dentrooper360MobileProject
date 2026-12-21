import { MONTH_VIEW_MAX_VISIBLE_EVENTS } from "../constants/schedule.constants";
import { monthViewChipRowHeight } from "./monthViewChipRowHeight";

export function chipCapacityForEventsHeight(availableHeight: number): number {
  const chipRowHeight = Math.max(monthViewChipRowHeight(), 1);
  return Math.min(
    MONTH_VIEW_MAX_VISIBLE_EVENTS,
    Math.max(0, Math.floor(availableHeight / chipRowHeight)),
  );
}
