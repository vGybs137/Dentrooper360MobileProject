/** Group items by a day key derived from each item. */
export function groupByDayKey<T, K extends string = string>(
  items: readonly T[],
  getDayKey: (item: T) => K,
): { dayKey: K; items: T[] }[] {
  const groups = new Map<K, T[]>();

  for (const item of items) {
    const dayKey = getDayKey(item);
    const existing = groups.get(dayKey);
    if (existing) {
      existing.push(item);
    } else {
      groups.set(dayKey, [item]);
    }
  }

  return [...groups.entries()].map(([dayKey, grouped]) => ({
    dayKey,
    items: grouped,
  }));
}
