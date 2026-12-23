import { readPendingClinicSqliteDeletes } from "./readPendingClinicSqliteDeletes";
import { writePendingClinicSqliteDeletes } from "./writePendingClinicSqliteDeletes";

/** Remember SQLite files that could not be unlinked while a connection held them. */
export async function queuePendingClinicSqliteDeletes(
  dbNames: readonly string[],
): Promise<void> {
  const existing = await readPendingClinicSqliteDeletes();
  await writePendingClinicSqliteDeletes([...existing, ...dbNames]);
}
