import { readPendingClinicSqliteKeyDeletes } from "./readPendingClinicSqliteKeyDeletes";
import { writePendingClinicSqliteKeyDeletes } from "./writePendingClinicSqliteKeyDeletes";

/** Drops stale deletion obligations after the same operator store is live again. */
export async function cancelPendingClinicSqliteKeyDeletes(
  customerId: string,
  operatorId: string,
  dbName: string,
): Promise<void> {
  const existing = await readPendingClinicSqliteKeyDeletes();
  const remaining = existing.filter(
    (entry) =>
      !(
        entry.customerId === customerId &&
        entry.operatorId === operatorId &&
        entry.dbName === dbName
      ),
  );
  if (remaining.length !== existing.length) {
    await writePendingClinicSqliteKeyDeletes(remaining);
  }
}
