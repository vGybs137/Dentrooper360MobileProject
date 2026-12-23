import { minutesToY } from "./minutesToY";
import { MINUTES_PER_DAY } from "./timeGrid.constants";

/** Total scrollable height for a full 24h day column. */
export function gridHeightForDay(pxPerMinute: number, hourGap = 0): number {
  return minutesToY(MINUTES_PER_DAY, pxPerMinute, hourGap);
}
