export function shouldIgnoreStalePagerSelection(
  pageIndex: number,
  centerIndex: number,
  now: number,
  ignoreNonCenterUntil: number,
): boolean {
  return now < ignoreNonCenterUntil && pageIndex !== centerIndex;
}
