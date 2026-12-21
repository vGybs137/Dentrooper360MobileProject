import type { DayKey } from "./calendar.types";
import { coerceDayViewDayKey } from "./coerceDayViewDayKey";
import { addDays } from "./addDays";
import { parseDayKey } from "./parseDayKey";
import { toDayKey } from "./toDayKey";
import { DAY_PAGER_RADIUS } from "./dayPager.constants";
import { isSundayDayKey } from "./isSundayDayKey";

/**
 * Day-pager window centered on `centerDayKey`, skipping Sundays so swipe
 * navigation goes Saturday → Monday.
 */
export function buildDayViewWindow(
  centerDayKey: DayKey,
  radius: number = DAY_PAGER_RADIUS,
): DayKey[] {
  const centerKey = coerceDayViewDayKey(centerDayKey);
  const center = parseDayKey(centerKey);
  const before: DayKey[] = [];
  let offset = -1;

  while (before.length < radius) {
    const dayKey = toDayKey(addDays(center, offset));
    if (!isSundayDayKey(dayKey)) {
      before.unshift(dayKey);
    }
    offset -= 1;
  }

  const after: DayKey[] = [];
  offset = 1;
  while (after.length < radius) {
    const dayKey = toDayKey(addDays(center, offset));
    if (!isSundayDayKey(dayKey)) {
      after.push(dayKey);
    }
    offset += 1;
  }

  return [...before, centerKey, ...after];
}
