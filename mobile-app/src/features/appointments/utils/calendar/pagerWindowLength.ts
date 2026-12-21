import { PAGER_WINDOW_RADIUS } from "./pagerWindow.constants";

export function pagerWindowLength(radius = PAGER_WINDOW_RADIUS): number {
  return radius * 2 + 1;
}
