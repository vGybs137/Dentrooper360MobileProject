import type { DayKey } from "./calendar.types";
import { addDays } from "./addDays";
import { parseDayKey } from "./parseDayKey";
import { toDayKey } from "./toDayKey";
import { isSundayDayKey } from "./isSundayDayKey";

/** If `dayKey` is Sunday, return the following Monday; otherwise unchanged. */
export function coerceDayViewDayKey(dayKey: DayKey): DayKey {
  if (!isSundayDayKey(dayKey)) {
    return dayKey;
  }

  return toDayKey(addDays(parseDayKey(dayKey), 1));
}
