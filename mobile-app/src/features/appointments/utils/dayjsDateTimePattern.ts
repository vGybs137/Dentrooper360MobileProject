import {
  useSchedulePreferencesStore,
  type HourFormat,
} from "../state/schedulePreferencesStore";

/** dayjs pattern for date + clock time. */
export function dayjsDateTimePattern(hourFormat?: HourFormat): string {
  const resolved =
    hourFormat ?? useSchedulePreferencesStore.getState().hourFormat;
  return resolved === "24h" ? "D MMM, HH:mm" : "D MMM, h:mm A";
}
