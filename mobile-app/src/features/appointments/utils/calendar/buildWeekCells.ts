import type { DayCellModel, DayKey, YearMonth } from "./calendar.types";
import { addDays } from "./addDays";
import { parseDayKey } from "./parseDayKey";
import { sameDay } from "./sameDay";
import { todayCalendarDate } from "./todayCalendarDate";
import { toDayKey } from "./toDayKey";
import { WEEK_DAYS } from "./weekPager.constants";

export type BuildWeekCellsOptions = {
  /** Override “today” for tests / screenshots. */
  today?: ReturnType<typeof todayCalendarDate>;
};

/**
 * Builds 7 day cells for an absolute calendar week starting at `weekStartKey`.
 * `focusMonth` drives muted (out-of-month) styling across month boundaries.
 */
export function buildWeekCells(
  weekStartKey: DayKey,
  focusMonth: YearMonth,
  options: BuildWeekCellsOptions = {},
): DayCellModel[] {
  const today = options.today ?? todayCalendarDate();
  const start = parseDayKey(weekStartKey);
  const cells: DayCellModel[] = [];

  for (let i = 0; i < WEEK_DAYS; i++) {
    const date = addDays(start, i);
    cells.push({
      date,
      dayKey: toDayKey(date),
      inCurrentMonth:
        date.year === focusMonth.year && date.month === focusMonth.month,
      isToday: sameDay(date, today),
    });
  }

  return cells;
}
