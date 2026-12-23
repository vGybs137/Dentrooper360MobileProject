import { getSlideFromRightOffset } from "./getSlideFromRightOffset";

export function getSlideFromRightToLeftOffset(
  enterProgress: number,
  exitProgress: number,
  width: number,
): number {
  "worklet";
  return getSlideFromRightOffset(enterProgress, width) - exitProgress * width;
}
