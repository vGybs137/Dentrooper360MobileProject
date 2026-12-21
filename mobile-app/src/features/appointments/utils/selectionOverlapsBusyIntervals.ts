import type { DayBusyInterval } from "./dayFreeHours.types";

/** Half-open [start, end) overlap against existing busy intervals. */
export function selectionOverlapsBusyIntervals(
  selectionStartMs: number,
  selectionEndMs: number,
  busy: readonly DayBusyInterval[],
): boolean {
  if (selectionEndMs <= selectionStartMs) {
    return false;
  }

  return busy.some(
    (interval) =>
      selectionStartMs < interval.endTime &&
      interval.startTime < selectionEndMs,
  );
}
