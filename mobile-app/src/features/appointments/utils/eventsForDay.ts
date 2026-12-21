import type { MonthDayEventPreview } from "../types";
import type { DayKey } from "./calendar";
import type { MonthEventsByDay } from "./scheduleAppointmentPreview.types";
import { EMPTY_DAY_EVENTS } from "./scheduleEvents.constants";

export function eventsForDay(
  eventsByDay: MonthEventsByDay | undefined,
  dayKey: DayKey,
): MonthDayEventPreview[] {
  return eventsByDay?.[dayKey] ?? EMPTY_DAY_EVENTS;
}
