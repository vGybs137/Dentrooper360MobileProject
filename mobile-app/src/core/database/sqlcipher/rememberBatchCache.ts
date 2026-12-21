import type { RecordIdCache } from "./RecordIdCache";

const ADD_TO_RECORD_CACHE = 1;
const REMOVE_FROM_RECORD_CACHE = -1;

type CacheBatchOperation = readonly [
  number,
  string | null,
  unknown,
  (readonly (readonly unknown[])[])?,
];

export function rememberBatchCache(
  cache: RecordIdCache,
  operations: readonly CacheBatchOperation[],
): void {
  for (const operation of operations) {
    const behavior = operation[0];
    const table = operation[1];
    if (
      (behavior !== ADD_TO_RECORD_CACHE &&
        behavior !== REMOVE_FROM_RECORD_CACHE) ||
      !table
    ) {
      continue;
    }

    const argBatches = operation[3] ?? [];
    for (const args of argBatches) {
      const id = args[0];
      if (typeof id !== "string") {
        continue;
      }
      if (behavior === ADD_TO_RECORD_CACHE) {
        cache.mark(table, id);
      } else {
        cache.remove(table, id);
      }
    }
  }
}
