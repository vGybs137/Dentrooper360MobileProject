import {
  addDays,
  parseDayKey,
  todayCalendarDate,
  toDayKey,
  type DayKey,
} from "../utils/calendar";

import { matchFirstPattern, type QuickAddPattern } from "./matchFirstPattern";
import type { QuickAddSpanHit } from "./quickAdd.types";

type CalendarAnchor = ReturnType<typeof todayCalendarDate>;
type WeekdayMode = "this" | "next";

const WEEKDAY_NAME_TO_INDEX: Record<string, number> = {
  sunday: 0,
  monday: 1,
  tuesday: 2,
  wednesday: 3,
  thursday: 4,
  friday: 5,
  saturday: 6,
};

/**
 * Resolves a weekday relative to an anchor date.
 * - `this`: upcoming including today
 * - `next`: upcoming excluding today (at least +1 day)
 * - bare weekday: same as `this`
 */
function dayKeyForWeekday(
  anchor: CalendarAnchor,
  weekday: number,
  mode: WeekdayMode,
): DayKey {
  const anchorDate = new Date(anchor.year, anchor.month, anchor.day);
  const current = anchorDate.getDay();
  let delta = weekday - current;
  if (mode === "next") {
    if (delta <= 0) delta += 7;
  } else if (delta < 0) {
    delta += 7;
  }
  return toDayKey(addDays(anchor, delta));
}

function weekdayDayKey(
  anchor: CalendarAnchor,
  weekdayName: string,
  mode: WeekdayMode,
): DayKey | null {
  const weekday = WEEKDAY_NAME_TO_INDEX[weekdayName.toLowerCase()];
  if (weekday == null) return null;
  return dayKeyForWeekday(anchor, weekday, mode);
}

const DATE_PATTERNS: readonly QuickAddPattern<CalendarAnchor, DayKey>[] = [
  {
    regex: /\b(today)\b/i,
    confidence: 1,
    resolve: (_match, anchor) => toDayKey(anchor),
  },
  {
    regex: /\b(tomorrow)\b/i,
    confidence: 1,
    resolve: (_match, anchor) => toDayKey(addDays(anchor, 1)),
  },
  {
    regex:
      /\b(this|next)\s+(sunday|monday|tuesday|wednesday|thursday|friday|saturday)\b/i,
    confidence: 0.95,
    resolve: (match, anchor) =>
      weekdayDayKey(anchor, match[2], match[1].toLowerCase() as WeekdayMode),
  },
  {
    regex:
      /\bon\s+(sunday|monday|tuesday|wednesday|thursday|friday|saturday)\b/i,
    confidence: 0.9,
    resolve: (match, anchor) => weekdayDayKey(anchor, match[1], "this"),
  },
  {
    // Bare weekday at start / after comma — "Friday, endo…"
    regex:
      /(?:^|,\s*)(sunday|monday|tuesday|wednesday|thursday|friday|saturday)\b/i,
    confidence: 0.85,
    resolve: (match, anchor) => weekdayDayKey(anchor, match[1], "this"),
  },
];

/** Finds the first relative date phrase; the span covers the full matched phrase. */
export function extractAppointmentDate(
  text: string,
  referenceDayKey?: DayKey,
): (QuickAddSpanHit & { value: DayKey }) | null {
  const anchor = referenceDayKey
    ? parseDayKey(referenceDayKey)
    : todayCalendarDate();
  return matchFirstPattern(text, DATE_PATTERNS, anchor);
}
