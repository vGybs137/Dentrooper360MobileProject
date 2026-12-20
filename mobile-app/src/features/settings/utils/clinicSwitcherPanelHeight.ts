import { semantic } from "@/design-system";

import { PROFILE_OPTION_HEIGHT } from "../constants/settingsProfile.constants";

const SEPARATOR_HEIGHT = 1;

/** Expanded height of the switcher panel: separator, option rows and their gaps. */
export function clinicSwitcherPanelHeight(rowCount: number): number {
  return (
    SEPARATOR_HEIGHT +
    semantic.space.stack.compact +
    rowCount * PROFILE_OPTION_HEIGHT +
    Math.max(rowCount - 1, 0) * semantic.space.gap.compact +
    semantic.space.stack.compact
  );
}
