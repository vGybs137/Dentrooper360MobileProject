import { minutesSpanToHeight } from "./minutesSpanToHeight";
import { workingWindowMinutes } from "./workingWindowMinutes";

/** Grid height for an inclusive local hour range (`endHour` label row included). */
export function gridHeightForHourRange(
  startHour: number,
  endHour: number,
  pxPerMinute: number,
  hourGap = 0,
): number {
  const { startMinutes, endMinutes } = workingWindowMinutes(startHour, endHour);
  return minutesSpanToHeight(startMinutes, endMinutes, pxPerMinute, hourGap);
}
