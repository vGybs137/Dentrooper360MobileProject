import { workingWindowMinutes } from "./calendar";
import type { DayBusyInterval, DayFreeInterval } from "./dayFreeHours.types";

function minutesFromDayStart(timestampMs: number, dayStartMs: number): number {
  return (timestampMs - dayStartMs) / 60_000;
}

function mergeBusyIntervals(
  intervals: DayFreeInterval[],
): DayFreeInterval[] {
  if (intervals.length === 0) {
    return [];
  }

  const sorted = [...intervals].sort(
    (left, right) => left.startMinutes - right.startMinutes,
  );
  const merged: DayFreeInterval[] = [sorted[0]];

  for (let index = 1; index < sorted.length; index += 1) {
    const current = sorted[index];
    const last = merged[merged.length - 1];

    if (current.startMinutes <= last.endMinutes) {
      last.endMinutes = Math.max(last.endMinutes, current.endMinutes);
      continue;
    }

    merged.push({ ...current });
  }

  return merged;
}

export function computeDayFreeIntervals(
  events: readonly DayBusyInterval[],
  startHour: number,
  endHour: number,
  dayStartMs: number,
): DayFreeInterval[] {
  const { startMinutes, endMinutes } = workingWindowMinutes(startHour, endHour);

  const busy = mergeBusyIntervals(
    events
      .map((event) => ({
        startMinutes: Math.max(
          startMinutes,
          minutesFromDayStart(event.startTime, dayStartMs),
        ),
        endMinutes: Math.min(
          endMinutes,
          minutesFromDayStart(event.endTime, dayStartMs),
        ),
      }))
      .filter((interval) => interval.endMinutes > interval.startMinutes),
  );

  const free: DayFreeInterval[] = [];
  let cursor = startMinutes;

  for (const interval of busy) {
    if (interval.startMinutes > cursor) {
      free.push({
        startMinutes: cursor,
        endMinutes: interval.startMinutes,
      });
    }

    cursor = Math.max(cursor, interval.endMinutes);
  }

  if (cursor < endMinutes) {
    free.push({ startMinutes: cursor, endMinutes });
  }

  return free;
}
