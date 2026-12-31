import type { PendingClinicSqliteFileDelete } from "./readPendingClinicSqliteDeletes";

/** True when two file-deletion obligations name the same store and incarnation. */
export function samePendingClinicSqliteFileDelete(
  left: PendingClinicSqliteFileDelete,
  right: PendingClinicSqliteFileDelete,
): boolean {
  return (
    left.dbName === right.dbName &&
    left.customerId === right.customerId &&
    left.operatorId === right.operatorId &&
    left.incarnation === right.incarnation
  );
}
