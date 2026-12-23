import { semantic } from "@/design-system";
import { MONTH_QUICK_ADD_COLLAPSED_HEIGHT } from "../constants/schedule.constants";

export function monthViewQuickAddHeight(): number {
  return MONTH_QUICK_ADD_COLLAPSED_HEIGHT + semantic.space.stack.compact * 2;
}
