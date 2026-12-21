import type { MonthDayEventPreview } from "../types";
import type { DayKey, MonthKey } from "./calendar";

export type AppointmentTypeLookup = Map<
  string,
  { color: string | null; name: string }
>;

export type MonthEventsByDay = Record<DayKey, MonthDayEventPreview[]>;
export type MonthAppointmentsCache = Record<MonthKey, MonthEventsByDay>;
export type WeekAppointmentsCache = Record<DayKey, MonthEventsByDay>;
