import { addDays } from "./addDays";
import type { DayKey, WeekdayIndex } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { toDayKey } from "./toDayKey";
import { weekdayOffset } from "./weekdayOffset";

/** DayKey of the first day of the week that contains `dayKey`. */
export function weekStartDayKey(
  dayKey: DayKey,
  weekStartsOn: WeekdayIndex = 0,
): DayKey {
  const date = parseDayKey(dayKey);
  return toDayKey(addDays(date, -weekdayOffset(date, weekStartsOn)));
}
