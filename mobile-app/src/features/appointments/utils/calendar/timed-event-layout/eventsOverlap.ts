import type { TimedEventInput } from "./timedEventLayout.types";

/** Half-open intervals [start, end) overlap when each starts before the other ends. */
export function eventsOverlap(
  a: Pick<TimedEventInput, "startMinutes" | "endMinutes">,
  b: Pick<TimedEventInput, "startMinutes" | "endMinutes">,
): boolean {
  return a.startMinutes < b.endMinutes && b.startMinutes < a.endMinutes;
}
