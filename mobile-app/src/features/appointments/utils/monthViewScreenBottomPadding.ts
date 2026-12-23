import { semantic } from "@/design-system";
import type { MonthViewLayoutInsets } from "./monthViewLayout.types";

/**
 * Space below the calendar: native tab bar, system home/nav inset, and
 * ScheduleScreenLayout's compact bottom padding.
 */
export function monthViewScreenBottomPadding(
  insets: MonthViewLayoutInsets,
  tabBarInset: number,
): number {
  return tabBarInset + insets.bottom + semantic.space.stack.compact;
}
