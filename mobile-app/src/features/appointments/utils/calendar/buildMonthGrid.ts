import { addDays } from "./addDays";
import { sameDay } from "./sameDay";
import { startOfMonth } from "./startOfMonth";
import { todayCalendarDate } from "./todayCalendarDate";
import { toDayKey } from "./toDayKey";
import { toMonthKey } from "./toMonthKey";
import { weekdayOffset } from "./weekdayOffset";
import type {
  DayCellModel,
  MonthGrid,
  WeekdayIndex,
  YearMonth,
} from "./calendar.types";
import { MONTH_GRID_CELL_COUNT } from "./monthGrid.constants";

export type BuildMonthGridOptions = {
  /** 0 = Sunday (default), 1 = Monday, … */
  weekStartsOn?: WeekdayIndex;
  /** Override "today" for tests / screenshots. */
  today?: ReturnType<typeof todayCalendarDate>;
};

/**
 * Builds a fixed 6×7 month grid including leading/trailing out-of-month days.
 */
export function buildMonthGrid(
  yearMonth: YearMonth,
  options: BuildMonthGridOptions = {},
): MonthGrid {
  const weekStartsOn = options.weekStartsOn ?? 0;
  const today = options.today ?? todayCalendarDate();
  const first = startOfMonth(yearMonth);
  const leading = weekdayOffset(first, weekStartsOn);
  const gridStart = addDays(first, -leading);

  const cells: DayCellModel[] = [];
  for (let i = 0; i < MONTH_GRID_CELL_COUNT; i++) {
    const date = addDays(gridStart, i);
    cells.push({
      date,
      dayKey: toDayKey(date),
      inCurrentMonth:
        date.year === yearMonth.year && date.month === yearMonth.month,
      isToday: sameDay(date, today),
    });
  }

  return {
    yearMonth,
    monthKey: toMonthKey(yearMonth),
    cells,
  };
}
