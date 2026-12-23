export function getSlideFromRightOffset(
  progress: number,
  width: number,
): number {
  "worklet";
  return (1 - progress) * width;
}
