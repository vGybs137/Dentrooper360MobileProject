import { readPendingClinicSqliteDeletes } from "./readPendingClinicSqliteDeletes";
import { withPendingClinicSqliteDeletionLock } from "./withPendingClinicSqliteDeletionLock";
import { writePendingClinicSqliteDeletes } from "./writePendingClinicSqliteDeletes";
import type { PendingClinicSqliteFileDelete } from "./readPendingClinicSqliteDeletes";

function asPendingFileDelete(
  value: string | PendingClinicSqliteFileDelete,
): PendingClinicSqliteFileDelete {
  if (typeof value === "string") {
    return {
      dbName: value,
      customerId: null,
      operatorId: null,
      incarnation: null,
    };
  }
  return value;
}

/** Remember SQLite files that could not be unlinked while a connection held them. */
export async function queuePendingClinicSqliteDeletes(
  dbNames: readonly (string | PendingClinicSqliteFileDelete)[],
): Promise<void> {
  await withPendingClinicSqliteDeletionLock(async () => {
    const existing = await readPendingClinicSqliteDeletes();
    const next = [...existing];
    for (const value of dbNames.map(asPendingFileDelete)) {
      const alreadyQueued = next.some(
        (entry) =>
          entry.dbName === value.dbName &&
          entry.customerId === value.customerId &&
          entry.operatorId === value.operatorId &&
          entry.incarnation === value.incarnation,
      );
      if (!alreadyQueued) {
        next.push(value);
      }
    }
    await writePendingClinicSqliteDeletes(next);
  });
}
