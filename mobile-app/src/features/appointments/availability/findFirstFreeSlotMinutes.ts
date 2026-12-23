import { workingWindowMinutes } from "../utils/calendar";

type BusyInterval = { startTime: number; endTime: number };

export function findFirstFreeSlotMinutes(
  events: BusyInterval[],
  startHour: number,
  endHour: number,
  durationMinutes: number,
  dayStartMs: number,
): number {
  const { startMinutes, endMinutes } = workingWindowMinutes(
    startHour,
    endHour,
  );
  const maxStart = endMinutes - durationMinutes;

  const overlaps = (start: number, end: number) =>
    events.some((event) => {
      const eventStart = (event.startTime - dayStartMs) / 60_000;
      const eventEnd = (event.endTime - dayStartMs) / 60_000;
      return start < eventEnd && end > eventStart;
    });

  for (
    let start = startMinutes;
    start <= maxStart;
    start += durationMinutes
  ) {
    if (!overlaps(start, start + durationMinutes)) {
      return start;
    }
  }

  return startMinutes;
}
