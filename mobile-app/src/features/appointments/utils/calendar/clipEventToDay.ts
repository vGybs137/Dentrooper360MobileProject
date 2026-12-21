import type { DayKey } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { MINUTES_PER_DAY } from "./timeGrid.constants";
import type { ClippedDayEvent } from "./timeGrid.types";
import { toLocalDate } from "./toLocalDate";

/**
 * Clips a timed event to one local calendar day.
 * Returns null when the event does not intersect `dayKey`.
 */
export function clipEventToDay(
  startMs: number,
  endMs: number,
  dayKey: DayKey,
): ClippedDayEvent | null {
  const dayStartMs = toLocalDate(parseDayKey(dayKey)).getTime();
  const dayEndMs = dayStartMs + MINUTES_PER_DAY * 60 * 1000;

  const clipStartMs = Math.max(startMs, dayStartMs);
  const clipEndMs = Math.min(endMs, dayEndMs);

  if (clipStartMs >= clipEndMs) return null;

  return {
    startMinutes: (clipStartMs - dayStartMs) / 60_000,
    endMinutes: (clipEndMs - dayStartMs) / 60_000,
  };
}
