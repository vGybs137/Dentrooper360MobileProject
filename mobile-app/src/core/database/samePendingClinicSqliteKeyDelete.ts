import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";

/** True when two key-deletion obligations name the same operator store incarnation. */
export function samePendingClinicSqliteKeyDelete(
  left: PendingClinicSqliteKeyDelete,
  right: PendingClinicSqliteKeyDelete,
): boolean {
  return (
    left.customerId === right.customerId &&
    left.operatorId === right.operatorId &&
    left.dbName === right.dbName &&
    left.incarnation === right.incarnation
  );
}
