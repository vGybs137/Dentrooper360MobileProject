import type { DayKey, YearMonth } from "./calendar.types";
import { addDays } from "./addDays";
import { parseDayKey } from "./parseDayKey";

/** Primary month for muted styling: mid-week day (stable for the week page). */
export function focusMonthForWeek(weekStartKey: DayKey): YearMonth {
  const mid = addDays(parseDayKey(weekStartKey), 3);
  return { year: mid.year, month: mid.month };
}
