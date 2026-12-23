import {
  useSchedulePreferencesStore,
  type HourFormat,
} from "../state/schedulePreferencesStore";

/** Locale that matches the preferred clock cycle for native pickers. */
export function hourFormatLocale(hourFormat?: HourFormat): string {
  const resolved =
    hourFormat ?? useSchedulePreferencesStore.getState().hourFormat;
  return resolved === "24h" ? "en-GB" : "en-US";
}
