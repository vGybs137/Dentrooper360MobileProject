import { assertPendingClinicSqliteKeyDelete } from "./assertPendingClinicSqliteKeyDelete";
import { readPendingClinicSqliteKeyDeletes } from "./readPendingClinicSqliteKeyDeletes";
import { writePendingClinicSqliteKeyDeletes } from "./writePendingClinicSqliteKeyDeletes";
import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";

/** Remembers a key that must be destroyed after its encrypted files are gone. */
export async function queuePendingClinicSqliteKeyDelete(
  entry: PendingClinicSqliteKeyDelete,
): Promise<void> {
  const verified = assertPendingClinicSqliteKeyDelete(entry);
  const existing = await readPendingClinicSqliteKeyDeletes();
  const alreadyQueued = existing.some(
    (item) =>
      item.customerId === verified.customerId &&
      item.operatorId === verified.operatorId &&
      item.dbName === verified.dbName &&
      item.incarnation === verified.incarnation,
  );
  if (alreadyQueued) {
    return;
  }
  await writePendingClinicSqliteKeyDeletes([...existing, verified]);
}
