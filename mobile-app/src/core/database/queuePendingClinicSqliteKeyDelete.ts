import { readPendingClinicSqliteKeyDeletes } from "./readPendingClinicSqliteKeyDeletes";
import { writePendingClinicSqliteKeyDeletes } from "./writePendingClinicSqliteKeyDeletes";
import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";

/** Remembers a key that must be destroyed after its encrypted files are gone. */
export async function queuePendingClinicSqliteKeyDelete(
  entry: PendingClinicSqliteKeyDelete,
): Promise<void> {
  const existing = await readPendingClinicSqliteKeyDeletes();
  const alreadyQueued = existing.some(
    (item) =>
      item.customerId === entry.customerId &&
      item.operatorId === entry.operatorId &&
      item.dbName === entry.dbName,
  );
  if (alreadyQueued) {
    return;
  }
  await writePendingClinicSqliteKeyDeletes([...existing, entry]);
}
