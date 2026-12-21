import dayjs from "dayjs";

import { t } from "@/localization";

import { APPOINTMENT_SEARCH_TIME_WINDOWS } from "../constants/appointmentSearch.constants";
import type {
  AppointmentSearchCustomRange,
  AppointmentSearchTimeWindow,
} from "../constants/appointmentSearch.types";
import { parseDayKey, toLocalDate, type DayKey } from "./calendar";

function formatCustomDayLabel(dayKey: DayKey): string {
  return dayjs(toLocalDate(parseDayKey(dayKey))).format("D MMM");
}

function normalizeCustomRange(
  range: AppointmentSearchCustomRange,
): AppointmentSearchCustomRange {
  if (range.startDayKey <= range.endDayKey) {
    return range;
  }

  return {
    startDayKey: range.endDayKey,
    endDayKey: range.startDayKey,
  };
}

export function appointmentSearchTimeWindowLabel(
  window: AppointmentSearchTimeWindow,
  customRange: AppointmentSearchCustomRange | null = null,
): string {
  if (window === "all") {
    return t("schedule:search.time.all");
  }

  if (window === "custom") {
    if (!customRange) {
      return t("schedule:search.time.custom");
    }

    const normalized = normalizeCustomRange(customRange);
    if (normalized.startDayKey === normalized.endDayKey) {
      return formatCustomDayLabel(normalized.startDayKey);
    }

    return `${formatCustomDayLabel(normalized.startDayKey)}–${formatCustomDayLabel(normalized.endDayKey)}`;
  }

  const option = APPOINTMENT_SEARCH_TIME_WINDOWS.find(
    (entry) => entry.id === window,
  );
  return option ? t(option.labelKey) : t("schedule:search.time.all");
}
