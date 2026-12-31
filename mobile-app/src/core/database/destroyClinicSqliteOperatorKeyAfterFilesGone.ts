import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import { readClinicSqliteFileHeader } from "./sqlcipher/clinicSqliteFileProbe";
import { deleteClinicSqliteOperatorKey } from "./sqlcipher/deleteClinicSqliteOperatorKey";
import { queuePendingClinicSqliteKeyDelete } from "./queuePendingClinicSqliteKeyDelete";

/**
 * Destroys the operator v2 key only after its encrypted files are gone.
 * The legacy device-wide v1 key is retained for remaining P1-05 and legacy files.
 */
export async function destroyClinicSqliteOperatorKeyAfterFilesGone(
  customerId: string,
  operatorId: string,
  dbName: string,
): Promise<void> {
  const verifiedName = assertOperatorClinicDbName(
    customerId,
    operatorId,
    dbName,
  );
  if (readClinicSqliteFileHeader(verifiedName)) {
    await queuePendingClinicSqliteKeyDelete({
      customerId,
      operatorId,
      dbName: verifiedName,
    });
    return;
  }

  await deleteClinicSqliteOperatorKey(customerId, operatorId);
}
