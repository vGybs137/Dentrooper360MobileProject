import { MINUTES_PER_HOUR } from "./timeGrid.constants";

/** Inclusive working-hour window as minutes from local midnight. */
export function workingWindowMinutes(
  startHour: number,
  endHour: number,
): { startMinutes: number; endMinutes: number } {
  const start = Math.max(0, Math.min(startHour, 23));
  const end = Math.max(start, Math.min(endHour, 23));
  return {
    startMinutes: start * MINUTES_PER_HOUR,
    endMinutes: (end + 1) * MINUTES_PER_HOUR,
  };
}
