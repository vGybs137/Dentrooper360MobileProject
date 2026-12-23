export type DayKeyedGroup<K extends string = string> = {
  dayKey: K;
};

function parseIsoDayLocalMs(dayKey: string): number {
  const [year, month, day] = dayKey.split("-").map(Number);
  return new Date(year, month - 1, day, 0, 0, 0, 0).getTime();
}

/**
 * Index of `todayKey`, or the temporally closest day group
 * (prefer future on equal distance). Returns -1 when empty.
 */
export function findClosestDayGroupIndex<K extends string = string>(
  groups: readonly DayKeyedGroup<K>[],
  todayKey: K,
): number {
  if (groups.length === 0) {
    return -1;
  }

  const todayIndex = groups.findIndex((group) => group.dayKey === todayKey);
  if (todayIndex >= 0) {
    return todayIndex;
  }

  const todayMs = parseIsoDayLocalMs(todayKey);
  let bestIndex = 0;
  let bestDistance = Number.POSITIVE_INFINITY;

  for (let index = 0; index < groups.length; index += 1) {
    const dayMs = parseIsoDayLocalMs(groups[index]!.dayKey);
    const distance = Math.abs(dayMs - todayMs);

    if (
      distance < bestDistance ||
      (distance === bestDistance && dayMs >= todayMs)
    ) {
      bestDistance = distance;
      bestIndex = index;
    }
  }

  return bestIndex;
}
