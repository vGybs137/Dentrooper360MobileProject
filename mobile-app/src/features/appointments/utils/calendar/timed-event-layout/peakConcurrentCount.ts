import type { TimedEventInput } from "./timedEventLayout.types";

/** Sweep-line peak concurrency for half-open [start, end) intervals. */
export function peakConcurrentCount(events: TimedEventInput[]): number {
  if (events.length === 0) return 0;

  type Point = { minute: number; delta: number };
  const points: Point[] = [];
  for (const event of events) {
    points.push({ minute: event.startMinutes, delta: 1 });
    points.push({ minute: event.endMinutes, delta: -1 });
  }
  points.sort((a, b) => a.minute - b.minute || a.delta - b.delta);

  let current = 0;
  let peak = 0;
  for (const point of points) {
    current += point.delta;
    peak = Math.max(peak, current);
  }
  return peak;
}
