import { primitives } from "@/design-system";
import { MONTH_VIEW_CHIP_LINE_HEIGHT } from "../constants/schedule.constants";

export function monthViewOverflowRowHeight(): number {
  return MONTH_VIEW_CHIP_LINE_HEIGHT + primitives.space[2];
}
