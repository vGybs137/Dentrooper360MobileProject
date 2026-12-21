import { addDays } from "./addDays";
import type { DayKey } from "./calendar.types";
import { parseDayKey } from "./parseDayKey";
import { toDayKey } from "./toDayKey";

/** Advance a week-start DayKey by `delta` weeks. */
export function addWeeks(weekStartKey: DayKey, delta: number): DayKey {
  return toDayKey(addDays(parseDayKey(weekStartKey), delta * 7));
}
