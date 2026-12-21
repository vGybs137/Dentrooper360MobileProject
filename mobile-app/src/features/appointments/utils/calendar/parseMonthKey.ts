import type { MonthKey, YearMonth } from "./calendar.types";

export function parseMonthKey(monthKey: MonthKey): YearMonth {
  const [y, m] = monthKey.split("-").map(Number);
  return { year: y, month: m - 1 };
}
