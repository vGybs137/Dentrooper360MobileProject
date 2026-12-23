import type { ClippedDayEvent } from "./timeGrid.types";
import { workingWindowMinutes } from "./workingWindowMinutes";

/** Clips a day-local timed span to the working-hour window. */
export function clipEventToWorkingWindow(
  startMinutes: number,
  endMinutes: number,
  startHour: number,
  endHour: number,
): ClippedDayEvent | null {
  const { startMinutes: windowStart, endMinutes: windowEnd } =
    workingWindowMinutes(startHour, endHour);
  const clipStart = Math.max(startMinutes, windowStart);
  const clipEnd = Math.min(endMinutes, windowEnd);
  if (clipStart >= clipEnd) return null;
  return { startMinutes: clipStart, endMinutes: clipEnd };
}
