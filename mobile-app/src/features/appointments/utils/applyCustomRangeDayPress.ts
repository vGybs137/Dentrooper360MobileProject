import type { AppointmentSearchCustomRange } from "../constants/appointmentSearch.types";
import type { DayKey } from "./calendar";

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
 * Two-tap custom range selection.
 * - 1st tap -> pending start (filter not applied yet)
 * - 2nd tap same day -> single-day range complete
 * - 2nd tap other day -> multi-day range complete
 */
export function applyCustomRangeDayPress(
  pendingStartDayKey: DayKey | null,
  dayKey: DayKey,
): {
  pendingStartDayKey: DayKey | null;
  range: AppointmentSearchCustomRange | null;
  completed: boolean;
} {
  if (pendingStartDayKey == null) {
    return {
      pendingStartDayKey: dayKey,
      range: null,
      completed: false,
    };
  }

  if (pendingStartDayKey === dayKey) {
    return {
      pendingStartDayKey: null,
      range: { startDayKey: dayKey, endDayKey: dayKey },
      completed: true,
    };
  }

  return {
    pendingStartDayKey: null,
    range: normalizeCustomRange({
      startDayKey: pendingStartDayKey,
      endDayKey: dayKey,
    }),
    completed: true,
  };
}
