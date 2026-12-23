import type { MonthDayEventPreview } from "../types";
import type { MonthEventsByDay } from "./scheduleAppointmentPreview.types";

export const EMPTY_DAY_EVENTS: MonthDayEventPreview[] = [];

/** Stable empty month map so unloaded months don't break memoization. */
export const EMPTY_MONTH_EVENTS: MonthEventsByDay = {};
