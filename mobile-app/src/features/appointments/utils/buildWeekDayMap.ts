import type { Appointment } from "@/core/database";

import {
  addDays,
  clipEventToDay,
  parseDayKey,
  toDayKey,
  WEEK_DAYS,
  type DayKey,
} from "./calendar";
import type {
  AppointmentTypeLookup,
  MonthEventsByDay,
} from "./scheduleAppointmentPreview.types";
import { toAppointmentPreview } from "./toAppointmentPreview";

export function buildWeekDayMap(
  appointments: Appointment[],
  types: AppointmentTypeLookup,
  weekStartKey: DayKey,
): MonthEventsByDay {
  const sorted = [...appointments].sort(
    (a, b) => a.startTime.getTime() - b.startTime.getTime(),
  );
  const weekStart = parseDayKey(weekStartKey);
  const map: MonthEventsByDay = {};

  for (const appointment of sorted) {
    const preview = toAppointmentPreview(appointment, types);
    const startMs = appointment.startTime.getTime();
    const endMs = appointment.endTime.getTime();

    for (let offset = 0; offset < WEEK_DAYS; offset++) {
      const dayKey = toDayKey(addDays(weekStart, offset));
      if (!clipEventToDay(startMs, endMs, dayKey)) continue;

      const bucket = map[dayKey] ?? (map[dayKey] = []);
      if (bucket.some((event) => event.id === preview.id)) continue;
      bucket.push(preview);
    }
  }

  return map;
}
