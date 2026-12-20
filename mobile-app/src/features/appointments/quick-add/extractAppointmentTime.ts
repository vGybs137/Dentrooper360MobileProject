import { MINUTES_PER_HOUR, workingWindowMinutes } from "../utils/calendar";

import { matchFirstPattern, type QuickAddPattern } from "./matchFirstPattern";
import type { QuickAddSpanHit } from "./quickAdd.types";

type WorkingHours = { startHour: number; endHour: number };

/** Picks AM or PM for a bare hour so it lands inside the working window when possible. */
function resolveBareHour(
  hour: number,
  startHour: number,
  endHour: number,
): number {
  const { startMinutes, endMinutes } = workingWindowMinutes(startHour, endHour);
  const am = hour * MINUTES_PER_HOUR;
  const pm = hour >= 1 && hour <= 11 ? (hour + 12) * MINUTES_PER_HOUR : null;

  const amInWindow = am >= startMinutes && am < endMinutes;
  const pmInWindow = pm != null && pm >= startMinutes && pm < endMinutes;

  if (hour <= 11 && !amInWindow && pmInWindow && pm != null) {
    return pm;
  }
  if (hour >= 13) return am;
  if (amInWindow) return am;
  if (pmInWindow && pm != null) return pm;
  return am;
}

function applyMeridiem(hour: number, meridiem: string): number {
  if (meridiem.startsWith("p") && hour < 12) return hour + 12;
  if (meridiem.startsWith("a") && hour === 12) return 0;
  return hour;
}

function clockTimeMinutes(match: RegExpMatchArray): number | null {
  const hour = Number(match[1]);
  const minute = Number(match[2]);
  if (!Number.isFinite(hour) || !Number.isFinite(minute)) return null;
  if (minute < 0 || minute > 59) return null;
  const meridiem = match[3]?.toLowerCase();
  if (meridiem) {
    if (hour < 1 || hour > 12) return null;
    return applyMeridiem(hour, meridiem) * MINUTES_PER_HOUR + minute;
  }
  if (hour > 23) return null;
  return hour * MINUTES_PER_HOUR + minute;
}

function meridiemHourMinutes(match: RegExpMatchArray): number | null {
  const hour = Number(match[1]);
  if (!Number.isFinite(hour) || hour < 1 || hour > 12) return null;
  return applyMeridiem(hour, match[2].toLowerCase()) * MINUTES_PER_HOUR;
}

function bareHourMinutes(
  match: RegExpMatchArray,
  { startHour, endHour }: WorkingHours,
): number | null {
  const hour = Number(match[1]);
  if (!Number.isFinite(hour) || hour < 0 || hour > 23) return null;
  return resolveBareHour(hour, startHour, endHour);
}

const TIME_PATTERNS: readonly QuickAddPattern<WorkingHours, number>[] = [
  {
    regex: /\b(?:at\s+)?(noon|midnight)\b/i,
    confidence: 0.95,
    resolve: (match) =>
      match[1].toLowerCase() === "noon" ? 12 * MINUTES_PER_HOUR : 0,
  },
  {
    // Allows optional space after "at": "at 3pm", "at3pm", "at3:00pm".
    regex: /\b(?:at\s*)?(\d{1,2}):(\d{2})\s*(a\.?m\.?|p\.?m\.?)?\b/i,
    confidence: 1,
    resolve: clockTimeMinutes,
  },
  {
    regex: /\b(?:at\s*)?(\d{1,2})\s*(a\.?m\.?|p\.?m\.?)\b/i,
    confidence: 0.9,
    resolve: meridiemHourMinutes,
  },
  {
    regex: /\bat\s*(\d{1,2})\b/i,
    confidence: 0.7,
    resolve: bareHourMinutes,
  },
];

/** Finds the first time phrase and resolves it to minutes from midnight. */
export function extractAppointmentTime(
  text: string,
  startHour: number,
  endHour: number,
): (QuickAddSpanHit & { value: number }) | null {
  return matchFirstPattern(text, TIME_PATTERNS, { startHour, endHour });
}
