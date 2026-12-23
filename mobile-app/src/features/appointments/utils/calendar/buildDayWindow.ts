import type { DayKey } from "./calendar.types";
import { addDays } from "./addDays";
import { parseDayKey } from "./parseDayKey";
import { toDayKey } from "./toDayKey";
import { DAY_PAGER_RADIUS } from "./dayPager.constants";

export function buildDayWindow(
  centerDayKey: DayKey,
  radius: number = DAY_PAGER_RADIUS,
): DayKey[] {
  const center = parseDayKey(centerDayKey);
  const days: DayKey[] = [];

  for (let offset = -radius; offset <= radius; offset++) {
    days.push(toDayKey(addDays(center, offset)));
  }

  return days;
}
