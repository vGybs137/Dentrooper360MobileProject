import type { YearMonth } from "./calendar.types";
import { startOfMonth } from "./startOfMonth";
import { toLocalDate } from "./toLocalDate";

export function formatYearMonthLabel(
  yearMonth: YearMonth,
  locale?: string,
): string {
  return new Intl.DateTimeFormat(locale, {
    month: "long",
    year: "numeric",
  }).format(toLocalDate(startOfMonth(yearMonth)));
}
