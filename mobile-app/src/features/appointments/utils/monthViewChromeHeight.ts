import { monthViewHeaderHeight } from "./monthViewHeaderHeight";
import { monthViewWeekdayHeight } from "./monthViewWeekdayHeight";

/** Header + weekday row above the pager. */
export function monthViewChromeHeight(): number {
  return monthViewHeaderHeight() + monthViewWeekdayHeight();
}
