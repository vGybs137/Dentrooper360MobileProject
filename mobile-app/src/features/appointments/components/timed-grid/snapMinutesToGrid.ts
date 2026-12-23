import { getDefaultAppointmentDurationMinutes } from "../../state/schedulePreferencesStore";
import { MINUTES_PER_HOUR } from "../../utils/calendar";

import { TIMED_GRID_SLOT_SNAP_MINUTES } from "./timedGridSlot.constants";

export function snapMinutesToGrid(
  minutes: number,
  startHour: number,
  endHour: number,
  snapMinutes = TIMED_GRID_SLOT_SNAP_MINUTES,
): number {
  const windowStart = startHour * MINUTES_PER_HOUR;
  const windowEnd =
    (endHour + 1) * MINUTES_PER_HOUR -
    getDefaultAppointmentDurationMinutes();
  const snapped = Math.floor(minutes / snapMinutes) * snapMinutes;
  return Math.max(windowStart, Math.min(snapped, windowEnd));
}
