/** Inclusive hour-row count for a working window (`endHour` included). */
export function hourRowCount(startHour: number, endHour: number): number {
  const start = Math.max(0, Math.min(startHour, 23));
  const end = Math.max(start, Math.min(endHour, 23));
  return end - start + 1;
}
