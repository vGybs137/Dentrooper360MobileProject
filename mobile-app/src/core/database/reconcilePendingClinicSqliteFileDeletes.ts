import { readPendingClinicSqliteDeletes } from "./readPendingClinicSqliteDeletes";
import type { PendingClinicSqliteFileDelete } from "./readPendingClinicSqliteDeletes";
import { samePendingClinicSqliteFileDelete } from "./samePendingClinicSqliteFileDelete";
import { withPendingClinicSqliteDeletionLock } from "./withPendingClinicSqliteDeletionLock";
import { writePendingClinicSqliteDeletes } from "./writePendingClinicSqliteDeletes";

/** Writes flush results without restoring cancelled items or dropping new ones. */
export async function reconcilePendingClinicSqliteFileDeletes(
  original: readonly PendingClinicSqliteFileDelete[],
  stillPending: readonly PendingClinicSqliteFileDelete[],
): Promise<void> {
  await withPendingClinicSqliteDeletionLock(async () => {
    const current = await readPendingClinicSqliteDeletes();
    const extras = current.filter(
      (entry) =>
        !original.some((item) => samePendingClinicSqliteFileDelete(item, entry)),
    );
    await writePendingClinicSqliteDeletes([...stillPending, ...extras]);
  });
}
