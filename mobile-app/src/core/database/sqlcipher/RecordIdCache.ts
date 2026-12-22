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
  ): (Row | string)[] {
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
