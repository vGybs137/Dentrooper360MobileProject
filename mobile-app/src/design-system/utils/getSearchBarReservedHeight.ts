import {
  SEARCH_BAR_COLLAPSED_HEIGHT,
} from "../components/searchBarLayout.constants";
import { semantic } from "../tokens";

/** Reserved viewport space for a bottom search bar above the safe area. */
export function getSearchBarReservedHeight(bottomInset: number): number {
  const verticalPad = semantic.space.stack.compact;
  return SEARCH_BAR_COLLAPSED_HEIGHT + verticalPad + verticalPad + bottomInset;
}
