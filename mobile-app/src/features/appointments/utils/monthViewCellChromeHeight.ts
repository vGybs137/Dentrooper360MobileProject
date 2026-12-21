import { primitives, semantic } from "@/design-system";
import { MONTH_VIEW_DAY_NUMBER_SIZE } from "../constants/schedule.constants";

/** Vertical padding inside a day cell that is not available for chips. */
export function monthViewCellChromeHeight(): number {
  return (
    semantic.space.stack.compact +
    primitives.space[2] +
    MONTH_VIEW_DAY_NUMBER_SIZE +
    semantic.space.stack.compact
  );
}
