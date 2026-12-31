import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import { confirmClinicSqliteArtifactsAbsent } from "./sqlcipher/confirmClinicSqliteArtifactsAbsent";
import { deleteClinicSqliteOperatorKey } from "./sqlcipher/deleteClinicSqliteOperatorKey";
import { queuePendingClinicSqliteKeyDelete } from "./queuePendingClinicSqliteKeyDelete";
import { readClinicSqliteDeletionIncarnation } from "./readClinicSqliteDeletionIncarnation";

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
  if (!confirmClinicSqliteArtifactsAbsent(verifiedName)) {
    await queuePendingClinicSqliteKeyDelete({
      customerId,
      operatorId,
      dbName: verifiedName,
      incarnation: await readClinicSqliteDeletionIncarnation(
        customerId,
        operatorId,
      ),
    });
    return;
  }

  await deleteClinicSqliteOperatorKey(customerId, operatorId);
}
