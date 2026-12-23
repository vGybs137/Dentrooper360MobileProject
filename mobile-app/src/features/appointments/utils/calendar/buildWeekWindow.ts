import type { DayKey } from "./calendar.types";
import { addWeeks } from "./addWeeks";
import { WEEK_PAGER_RADIUS } from "./weekPager.constants";

export function buildWeekWindow(
  centerWeekStart: DayKey,
  radius: number = WEEK_PAGER_RADIUS,
): DayKey[] {
  const weeks: DayKey[] = [];
  for (let offset = -radius; offset <= radius; offset++) {
    weeks.push(addWeeks(centerWeekStart, offset));
  }
  return weeks;
}
