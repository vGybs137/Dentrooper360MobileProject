import type { DayKey } from "../utils/calendar";

export type AppointmentSearchTimeWindow =
  | "all"
  | "past_week"
  | "next_week"
  | "past_3_months"
  | "next_3_months"
  | "custom";

export type AppointmentSearchTimeWindowOption = {
  id: Exclude<AppointmentSearchTimeWindow, "all">;
  labelKey: string;
};

/** Inclusive local-day range for the Custom time window. */
export type AppointmentSearchCustomRange = {
  startDayKey: DayKey;
  endDayKey: DayKey;
};

export type AppointmentSearchTimeRange = {
  startMs: number;
  endMs: number;
};
