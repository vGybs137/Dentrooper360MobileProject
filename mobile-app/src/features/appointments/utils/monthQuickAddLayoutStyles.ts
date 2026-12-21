import { semantic } from "@/design-system";

import {
  MONTH_QUICK_ADD_COLLAPSED_HEIGHT,
  MONTH_QUICK_ADD_EXPANDED_HEIGHT,
} from "../constants/schedule.constants";

/** Reserved row, floating slot and suggestion list placement for the month quick-add field. */
export function monthQuickAddLayoutStyles(verticalPad: number, sideInset: number) {
  return {
    reservedStyle: {
      height: MONTH_QUICK_ADD_COLLAPSED_HEIGHT + verticalPad * 2,
      zIndex: semantic.zIndex.sticky,
    },
    slotStyle: {
      position: "absolute" as const,
      left: 0,
      right: 0,
      bottom: verticalPad,
    },
    suggestionsStyle: {
      position: "absolute" as const,
      left: sideInset,
      right: sideInset,
      bottom: MONTH_QUICK_ADD_EXPANDED_HEIGHT + semantic.space.stack.compact,
    },
  };
}
