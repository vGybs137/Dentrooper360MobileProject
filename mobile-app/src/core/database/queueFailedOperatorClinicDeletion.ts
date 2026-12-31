import { queuePendingClinicSqliteDeletes } from "./queuePendingClinicSqliteDeletes";
import { queuePendingClinicSqliteKeyDelete } from "./queuePendingClinicSqliteKeyDelete";

/** Records durable file and key deletion obligations after an incomplete unlink. */
export async function queueFailedOperatorClinicDeletion(
  customerId: string,
  operatorId: string,
  dbName: string,
  incarnation: string,
): Promise<void> {
  await queuePendingClinicSqliteDeletes([
    {
      dbName,
      customerId,
      operatorId,
      incarnation,
    },
  ]);
  await queuePendingClinicSqliteKeyDelete({
    customerId,
    operatorId,
    dbName,
    incarnation,
  });
}
