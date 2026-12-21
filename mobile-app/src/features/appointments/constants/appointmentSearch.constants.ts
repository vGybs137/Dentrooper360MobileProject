import type {
  AppointmentSearchTimeWindow,
  AppointmentSearchTimeWindowOption,
} from "./appointmentSearch.types";

/** Selectable time pills — `all` is the unset default, not listed. */
export const APPOINTMENT_SEARCH_TIME_WINDOWS: readonly AppointmentSearchTimeWindowOption[] =
  [
    { id: "past_week", labelKey: "schedule:search.time.pastWeek" },
    { id: "next_week", labelKey: "schedule:search.time.nextWeek" },
    { id: "past_3_months", labelKey: "schedule:search.time.past3Months" },
    { id: "next_3_months", labelKey: "schedule:search.time.next3Months" },
    { id: "custom", labelKey: "schedule:search.time.custom" },
  ] as const;

export const DEFAULT_APPOINTMENT_SEARCH_TIME_WINDOW: AppointmentSearchTimeWindow =
  "all";
