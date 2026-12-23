import type { Appointment } from "@/core/database";

import { toDayKey } from "./calendar";
import type {
  AppointmentTypeLookup,
  MonthEventsByDay,
} from "./scheduleAppointmentPreview.types";
import { toAppointmentPreview } from "./toAppointmentPreview";

export function buildMonthDayMap(
  appointments: Appointment[],
  types: AppointmentTypeLookup,
): MonthEventsByDay {
  const sorted = [...appointments].sort(
    (a, b) => a.startTime.getTime() - b.startTime.getTime(),
  );
  const map: MonthEventsByDay = {};

  for (const appointment of sorted) {
    const dayKey = toDayKey(appointment.startTime);
    const bucket = map[dayKey] ?? (map[dayKey] = []);
    bucket.push(toAppointmentPreview(appointment, types));
  }

  return map;
}
