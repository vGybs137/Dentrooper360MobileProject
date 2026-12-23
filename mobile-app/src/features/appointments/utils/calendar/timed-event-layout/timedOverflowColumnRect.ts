/** Right-side strip reserved for a +N overflow chip. */
export function timedOverflowColumnRect(
  eventAreaWidth: number,
): { left: number; width: number } {
  const area = Math.min(1, Math.max(0, eventAreaWidth));
  return { left: area, width: 1 - area };
}
