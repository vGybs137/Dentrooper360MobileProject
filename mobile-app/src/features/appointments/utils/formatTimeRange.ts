import { getResolvedLocale } from "@/localization";

import {
  useSchedulePreferencesStore,
  type HourFormat,
} from "../state/schedulePreferencesStore";

export function formatTimeRange(
  startMs: number,
  endMs: number,
  hourFormat?: HourFormat,
  locale?: string,
): string {
  const format =
    hourFormat ?? useSchedulePreferencesStore.getState().hourFormat;
  const formatter = new Intl.DateTimeFormat(locale ?? getResolvedLocale(), {
    hour: "numeric",
    minute: "2-digit",
    hour12: format === "12h",
  });
  return `${formatter.format(new Date(startMs))} – ${formatter.format(new Date(endMs))}`;
}
