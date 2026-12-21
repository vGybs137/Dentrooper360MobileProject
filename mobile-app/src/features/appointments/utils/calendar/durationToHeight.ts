/** Linear height for a duration when hour gaps are not crossed (or gap is 0). */
export function durationToHeight(
  durationMinutes: number,
  pxPerMinute: number,
): number {
  return Math.max(0, durationMinutes) * pxPerMinute;
}
