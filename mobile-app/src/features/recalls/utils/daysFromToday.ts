import dayjs from "dayjs";

/** Whole-day difference from today (negative = past). */
export function daysFromToday(date: Date | null | undefined): number | null {
  if (!date || Number.isNaN(date.getTime())) {
    return null;
  }

  return dayjs(date).startOf("day").diff(dayjs().startOf("day"), "day");
}
