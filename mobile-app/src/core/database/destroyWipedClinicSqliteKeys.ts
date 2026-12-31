import { LEGACY_CLINIC_DB_NAME } from "./clinicDbNames.constants";
import { queueFailedOperatorClinicDeletion } from "./queueFailedOperatorClinicDeletion";
import { queuePendingClinicSqliteDeletes } from "./queuePendingClinicSqliteDeletes";
import { readClinicSqliteDeletionIncarnation } from "./readClinicSqliteDeletionIncarnation";
import { loadClinicRegistry } from "./registry/loadClinicRegistry";
import { confirmClinicSqliteArtifactsAbsent } from "./sqlcipher/confirmClinicSqliteArtifactsAbsent";
import { deleteAllClinicSqliteOperatorKeys } from "./sqlcipher/deleteAllClinicSqliteOperatorKeys";
import { deleteClinicSqliteOperatorKey } from "./sqlcipher/deleteClinicSqliteOperatorKey";

/** Destroys wipe keys only after every applicable SQLite artifact is confirmed gone. */
export async function destroyWipedClinicSqliteKeys(
  dbNames: ReadonlySet<string>,
): Promise<boolean> {
  const registry = await loadClinicRegistry();
  let allAbsent = true;

  for (const entry of Object.values(registry.clinics)) {
    if (!entry.customerId || !entry.operatorId || !entry.dbName) {
      continue;
    }
    if (!confirmClinicSqliteArtifactsAbsent(entry.dbName)) {
      allAbsent = false;
      await queueFailedOperatorClinicDeletion(
        entry.customerId,
        entry.operatorId,
        entry.dbName,
        await readClinicSqliteDeletionIncarnation(
          entry.customerId,
          entry.operatorId,
        ),
      );
      continue;
    }
    await deleteClinicSqliteOperatorKey(entry.customerId, entry.operatorId);
  }

  for (const dbName of dbNames) {
    if (!confirmClinicSqliteArtifactsAbsent(dbName)) {
      allAbsent = false;
      await queuePendingClinicSqliteDeletes([
        {
          dbName,
          customerId: null,
          operatorId: null,
          incarnation: null,
        },
      ]);
    }
  }

  if (!allAbsent || !confirmClinicSqliteArtifactsAbsent(LEGACY_CLINIC_DB_NAME)) {
    return false;
  }

  await deleteAllClinicSqliteOperatorKeys();
  return true;
}
