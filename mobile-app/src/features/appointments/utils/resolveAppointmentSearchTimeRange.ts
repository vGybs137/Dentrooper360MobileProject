import type {
  AppointmentSearchCustomRange,
  AppointmentSearchTimeRange,
  AppointmentSearchTimeWindow,
} from "../constants/appointmentSearch.types";
import {
  addDays,
  parseDayKey,
  toCalendarDate,
  toLocalDate,
  type CalendarDate,
} from "./calendar";

function addCalendarMonths(date: CalendarDate, delta: number): CalendarDate {
  const next = toLocalDate(date);
  next.setMonth(next.getMonth() + delta);
  return toCalendarDate(next);
}

function dayStartMs(date: CalendarDate): number {
  return toLocalDate(date).getTime();
}

function normalizeCustomRange(
  range: AppointmentSearchCustomRange,
): AppointmentSearchCustomRange {
  if (range.startDayKey <= range.endDayKey) {
    return range;
  }

  return {
    startDayKey: range.endDayKey,
    endDayKey: range.startDayKey,
  };
}

/**
 * Resolve a search window to local-day `[startMs, endMs)`.
 * `all` (no time filter selected) -> `null` (no SQL bounds).
 * `custom` without a range -> `null`.
 */
export function resolveAppointmentSearchTimeRange(
  window: AppointmentSearchTimeWindow,
  now: Date = new Date(),
  customRange: AppointmentSearchCustomRange | null = null,
): AppointmentSearchTimeRange | null {
  if (window === "all") {
    return null;
  }

  if (window === "custom") {
    if (!customRange) {
      return null;
    }

    const normalized = normalizeCustomRange(customRange);
    const start = parseDayKey(normalized.startDayKey);
    const endExclusive = addDays(parseDayKey(normalized.endDayKey), 1);
    return {
      startMs: dayStartMs(start),
      endMs: dayStartMs(endExclusive),
    };
  }

  const today = toCalendarDate(now);
  const todayStart = dayStartMs(today);
  const tomorrowStart = dayStartMs(addDays(today, 1));

  switch (window) {
    case "past_week":
      return {
        startMs: dayStartMs(addDays(today, -7)),
        endMs: tomorrowStart,
      };
    case "next_week":
      return {
        startMs: todayStart,
        endMs: dayStartMs(addDays(today, 7)),
      };
    case "past_3_months":
      return {
        startMs: dayStartMs(addCalendarMonths(today, -3)),
        endMs: tomorrowStart,
      };
    case "next_3_months":
      return {
        startMs: todayStart,
        endMs: dayStartMs(addCalendarMonths(today, 3)),
      };
    default: {
      const _exhaustive: never = window;
      return _exhaustive;
    }
  }
}
