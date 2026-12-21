import dayjs, { type Dayjs } from "dayjs";

import {
  addDays,
  parseDayKey,
  toDayKey,
  toLocalDate,
  weekStartDayKey,
  type WeekdayIndex,
} from "@/features/appointments";

import type { RecallDueBounds } from "./recallKpis.types";

export function getRecallDueBounds(
  referenceDate: Dayjs = dayjs(),
  weekStartsOn: WeekdayIndex = 1,
): RecallDueBounds {
  const todayStart = referenceDate.startOf("day");
  const tomorrowStart = todayStart.add(1, "day");
  const todayKey = toDayKey(todayStart.toDate());
  const weekStartKey = weekStartDayKey(todayKey, weekStartsOn);
  const weekEndExclusive = dayjs(
    toLocalDate(addDays(parseDayKey(weekStartKey), 7)),
  ).startOf("day");

  return { todayStart, tomorrowStart, weekEndExclusive };
}
