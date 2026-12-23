import type { MonthKey } from "./calendar";
import type {
  MonthAppointmentsCache,
  MonthEventsByDay,
} from "./scheduleAppointmentPreview.types";
import { EMPTY_MONTH_EVENTS } from "./scheduleEvents.constants";

export function monthEventsSlice(
  cache: MonthAppointmentsCache,
  monthKey: MonthKey,
): MonthEventsByDay {
  return cache[monthKey] ?? EMPTY_MONTH_EVENTS;
}
