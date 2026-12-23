import type { MobilePullMigration } from "./types";

export function toPullMigration(
  migration?: {
    from: number;
    tables: readonly string[];
    columns: readonly { table: string; columns: readonly string[] }[];
  } | null,
): MobilePullMigration | null {
  if (!migration) {
    return null;
  }

  return {
    from: migration.from,
    tables: [...migration.tables],
    columns: migration.columns.map((entry) => ({
      table: entry.table,
      columns: [...entry.columns],
    })),
  };
}
