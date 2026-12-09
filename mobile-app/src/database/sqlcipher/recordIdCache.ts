/**
 * Tracks record ids already delivered to WatermelonDB's JS cache.
 * Later queries return the id string instead of the full row. Sending the
 * row again is discarded and logs "full raw object was sent over the bridge".
 *
 * Cache flags match WatermelonDB's SQLite batch encoding:
 * 1 add (create; JS already holds the model), -1 remove (delete), 0 ignore (update).
 */
export class RecordIdCache {
  private readonly tables = new Map<string, Set<string>>();

  isCached(table: string, id: string): boolean {
    return this.tables.get(table)?.has(id) ?? false;
  }

  mark(table: string, id: string): void {
    const existing = this.tables.get(table);
    if (existing) {
      existing.add(id);
      return;
    }
    this.tables.set(table, new Set([id]));
  }

  remove(table: string, id: string): void {
    this.tables.get(table)?.delete(id);
  }

  clear(): void {
    this.tables.clear();
  }

  compact<Row extends { id?: unknown }>(
    table: string,
    rows: Row[],
  ): Array<Row | string> {
    return rows.map((row) => {
      const id = row.id;
      if (typeof id !== "string") {
        return row;
      }
      if (this.isCached(table, id)) {
        return id;
      }
      this.mark(table, id);
      return row;
    });
  }
}

const ADD_TO_RECORD_CACHE = 1;
const REMOVE_FROM_RECORD_CACHE = -1;

type CacheBatchOperation = readonly [
  number,
  string | null,
  unknown,
  ReadonlyArray<ReadonlyArray<unknown>>?,
];

export function rememberBatchCache(
  cache: RecordIdCache,
  operations: ReadonlyArray<CacheBatchOperation>,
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
