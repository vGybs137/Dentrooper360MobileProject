import { yToMinutesInWorkingWindow } from "../../utils/calendar";

import { snapMinutesToGrid } from "./snapMinutesToGrid";

export function minutesFromGridY(
  y: number,
  gridEdgeInset: number,
  gridStartHour: number,
  windowStartHour: number,
  windowEndHour: number,
  pxPerMinute: number,
  hourGap: number,
): number {
  const rawMinutes = yToMinutesInWorkingWindow(
    Math.max(0, y - gridEdgeInset),
    gridStartHour,
    pxPerMinute,
    hourGap,
  );
  return snapMinutesToGrid(rawMinutes, windowStartHour, windowEndHour);
}
