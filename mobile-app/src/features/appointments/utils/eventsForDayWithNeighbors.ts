import type { MonthDayEventPreview } from "../types";
import type { DayKey, MonthKey } from "./calendar";
import { eventsForDay } from "./eventsForDay";
import type { MonthEventsByDay } from "./scheduleAppointmentPreview.types";
import { EMPTY_DAY_EVENTS } from "./scheduleEvents.constants";

/**
 * Resolve events for a day using the page's month map plus prev/next neighbors
 * (leading/trailing out-of-month cells).
 */
export function eventsForDayWithNeighbors(
  dayKey: DayKey,
  monthKey: MonthKey,
  eventsByDay: MonthEventsByDay | undefined,
  prevMonthKey: MonthKey,
  prevMonthEventsByDay: MonthEventsByDay | undefined,
  nextMonthKey: MonthKey,
  nextMonthEventsByDay: MonthEventsByDay | undefined,
): MonthDayEventPreview[] {
  const dayMonthKey = dayKey.slice(0, 7) as MonthKey;
  if (dayMonthKey === monthKey) {
    return eventsForDay(eventsByDay, dayKey);
  }
  if (dayMonthKey === prevMonthKey) {
    return eventsForDay(prevMonthEventsByDay, dayKey);
  }
  if (dayMonthKey === nextMonthKey) {
    return eventsForDay(nextMonthEventsByDay, dayKey);
  }
  return EMPTY_DAY_EVENTS;
}
