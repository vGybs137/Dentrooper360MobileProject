import {
  MINUTES_PER_HOUR,
  minutesToYInWorkingWindow,
} from "../../utils/calendar";

export function buildHalfHourLineTops(
  startHour: number,
  endHour: number,
  pxPerMinute: number,
  hourGap: number,
  gridEdgeInset: number,
): number[] {
  const lines: number[] = [];
  const windowStartMinutes = startHour * MINUTES_PER_HOUR;
  const windowEndMinutes = (endHour + 1) * MINUTES_PER_HOUR;

  for (
    let minutes = windowStartMinutes + 30;
    minutes < windowEndMinutes;
    minutes += MINUTES_PER_HOUR
  ) {
    lines.push(
      gridEdgeInset +
        minutesToYInWorkingWindow(minutes, startHour, pxPerMinute, hourGap),
    );
  }
  return lines;
}
