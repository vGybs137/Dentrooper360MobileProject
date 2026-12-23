import { getResolvedLocale } from "@/localization";

import {
  useSchedulePreferencesStore,
  type HourFormat,
} from "../state/schedulePreferencesStore";

/** Hour-only label for timed-grid gutters (e.g. "9 AM" / "09"). */
export function formatHourLabel(
  hour: number,
  hourFormat?: HourFormat,
  locale?: string,
): string {
  const format =
    hourFormat ?? useSchedulePreferencesStore.getState().hourFormat;
  const anchor = new Date(2000, 0, 1, hour, 0, 0, 0);
  return new Intl.DateTimeFormat(locale ?? getResolvedLocale(), {
    hour: "numeric",
    hour12: format === "12h",
  })
    .format(anchor)
    .replace(/\s/g, "");
}
