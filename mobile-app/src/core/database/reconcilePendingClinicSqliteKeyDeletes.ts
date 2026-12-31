import { readPendingClinicSqliteKeyDeletes } from "./readPendingClinicSqliteKeyDeletes";
import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";
import { samePendingClinicSqliteKeyDelete } from "./samePendingClinicSqliteKeyDelete";
import { withPendingClinicSqliteDeletionLock } from "./withPendingClinicSqliteDeletionLock";
import { writePendingClinicSqliteKeyDeletes } from "./writePendingClinicSqliteKeyDeletes";

/** Writes flush results without restoring cancelled items or dropping new ones. */
export async function reconcilePendingClinicSqliteKeyDeletes(
  original: readonly PendingClinicSqliteKeyDelete[],
  stillPending: readonly PendingClinicSqliteKeyDelete[],
): Promise<void> {
  await withPendingClinicSqliteDeletionLock(async () => {
    const current = await readPendingClinicSqliteKeyDeletes();
    const extras = current.filter(
      (entry) =>
        !original.some((item) => samePendingClinicSqliteKeyDelete(item, entry)),
    );
    await writePendingClinicSqliteKeyDeletes([...stillPending, ...extras]);
  });
}
