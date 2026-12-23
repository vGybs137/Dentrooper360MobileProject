import {
  useSchedulePreferencesStore,
  type HourFormat,
} from "../state/schedulePreferencesStore";

/** dayjs pattern for a clock time (no date). */
export function dayjsTimePattern(hourFormat?: HourFormat): string {
  const resolved =
    hourFormat ?? useSchedulePreferencesStore.getState().hourFormat;
  return resolved === "24h" ? "HH:mm" : "h:mm A";
}
