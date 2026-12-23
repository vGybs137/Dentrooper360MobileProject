import { minutesToYInWorkingWindow } from "../../utils/calendar";

export function nowLineYForMinutes(
  nowMinutes: number,
  startHour: number,
  pxPerMinute: number,
  hourGap: number,
  gridEdgeInset: number,
): number {
  return (
    gridEdgeInset +
    minutesToYInWorkingWindow(nowMinutes, startHour, pxPerMinute, hourGap)
  );
}
