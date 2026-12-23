import {
  MINUTES_PER_HOUR,
  minutesToYInWorkingWindow,
} from "../../utils/calendar";

export function buildHourLineTops(
  startHour: number,
  endHour: number,
  pxPerMinute: number,
  hourGap: number,
  gridEdgeInset: number,
): number[] {
  const lines: number[] = [];
  for (let hour = startHour; hour <= endHour + 1; hour++) {
    lines.push(
      gridEdgeInset +
        minutesToYInWorkingWindow(
          hour * MINUTES_PER_HOUR,
          startHour,
          pxPerMinute,
          hourGap,
        ),
    );
  }
  return lines;
}
