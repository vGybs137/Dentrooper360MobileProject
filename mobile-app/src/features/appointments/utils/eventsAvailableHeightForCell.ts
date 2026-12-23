import { monthViewCellChromeHeight } from "./monthViewCellChromeHeight";

export function eventsAvailableHeightForCell(cellHeight: number): number {
  return Math.max(0, cellHeight - monthViewCellChromeHeight());
}
