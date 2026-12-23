import { workingWindowMinutes } from "./workingWindowMinutes";

export function isMinuteInWorkingWindow(
  minutesFromMidnight: number,
  startHour: number,
  endHour: number,
): boolean {
  const { startMinutes, endMinutes } = workingWindowMinutes(startHour, endHour);
  return (
    minutesFromMidnight >= startMinutes && minutesFromMidnight < endMinutes
  );
}
