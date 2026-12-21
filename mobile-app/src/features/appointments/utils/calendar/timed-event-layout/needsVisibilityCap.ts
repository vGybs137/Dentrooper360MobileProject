import { peakConcurrentCount } from "./peakConcurrentCount";
import type { TimedEventInput } from "./timedEventLayout.types";

export function needsVisibilityCap(
  events: TimedEventInput[],
  maxColumns: number,
  maxVisible: number,
): boolean {
  return (
    events.length > maxVisible ||
    maxColumns > maxVisible ||
    peakConcurrentCount(events) > maxVisible
  );
}
