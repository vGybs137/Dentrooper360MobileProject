import { readPendingClinicSqliteDeletes } from "./readPendingClinicSqliteDeletes";
import { withPendingClinicSqliteDeletionLock } from "./withPendingClinicSqliteDeletionLock";
import { writePendingClinicSqliteDeletes } from "./writePendingClinicSqliteDeletes";

/** Drops stale file-deletion obligations after the same operator store is live again. */
export async function cancelPendingClinicSqliteDeletes(
  customerId: string,
  operatorId: string,
  dbName: string,
): Promise<void> {
  await withPendingClinicSqliteDeletionLock(async () => {
    const existing = await readPendingClinicSqliteDeletes();
    const remaining = existing.filter(
      (entry) =>
        !(
          entry.dbName === dbName &&
          (entry.customerId == null ||
            entry.operatorId == null ||
            (entry.customerId === customerId && entry.operatorId === operatorId))
        ),
    );
    if (remaining.length !== existing.length) {
      await writePendingClinicSqliteDeletes(remaining);
    }
  });
}
