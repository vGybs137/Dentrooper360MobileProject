import { cancelPendingClinicSqliteDeletes } from "../cancelPendingClinicSqliteDeletes";
import { cancelPendingClinicSqliteKeyDeletes } from "../cancelPendingClinicSqliteKeyDeletes";
import { clinicSqliteFileUri } from "../clinicSqliteFileUri";
import type { ActiveOperatorScope } from "../readActiveOperatorScope";

import { assertClinicSqliteKeyScope } from "./assertClinicSqliteKeyScope";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { inspectBoundClinicSqliteArtifacts } from "./clinicSqliteFileProbe";
import { deleteClinicSqliteEncryptionBinding } from "./deleteClinicSqliteEncryptionBinding";
import { getOrCreateClinicSqliteOperatorKey } from "./getOrCreateClinicSqliteOperatorKey";
import { persistClinicSqliteEncryptionBinding } from "./persistClinicSqliteEncryptionBinding";
import { resolveExistingClinicSqliteKey } from "./resolveExistingClinicSqliteKey";
import { readClinicSqliteEncryptionBinding } from "./readClinicSqliteEncryptionBinding";
import { readClinicSqliteKey } from "./readClinicSqliteKey";
import { readClinicSqliteOperatorKey } from "./readClinicSqliteOperatorKey";
import { repairClinicSqliteOperatorKeyIndex } from "./repairClinicSqliteOperatorKeyIndex";
import { withClinicSqliteKeyLock } from "./withClinicSqliteKeyLock";
import { recoverClinicSqliteMigration } from "./recoverClinicSqliteMigration";

function assertArtifactsReady(
  inspection: ReturnType<typeof inspectBoundClinicSqliteArtifacts>,
): void {
  if (inspection.inaccessible || inspection.main === "inaccessible") {
    throw new Error(
      "Clinic database files could not be inspected. The file was left in place.",
    );
  }
  if (inspection.main === "unreadable") {
    throw new Error(
      "Clinic database header is unreadable. The file was left in place.",
    );
  }
}

async function resolveNewDatabaseKey(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<string> {
  const created = await getOrCreateClinicSqliteOperatorKey(
    scope.customerId,
    scope.operatorId,
  );
  assertClinicSqliteKeyScope(scope);
  await persistClinicSqliteEncryptionBinding(
    scope.customerId,
    scope.operatorId,
    dbName,
    "v2",
  );
  assertClinicSqliteKeyScope(scope);
  return created;
}

async function resolveExistingV2Key(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<string> {
  const operatorKey = await readClinicSqliteOperatorKey(
    scope.customerId,
    scope.operatorId,
  );
  assertClinicSqliteKeyScope(scope);
  if (!operatorKey) {
    throw new Error(
      "Encrypted clinic database key is missing. The file was left in place.",
    );
  }
  await withClinicSqliteKeyLock(() =>
    repairClinicSqliteOperatorKeyIndex(
      clinicSqliteOperatorKeyName(scope.customerId, scope.operatorId),
    ),
  );
  assertClinicSqliteKeyScope(scope);
  await persistClinicSqliteEncryptionBinding(
    scope.customerId,
    scope.operatorId,
    dbName,
    "v2",
  );
  assertClinicSqliteKeyScope(scope);
  return operatorKey;
}

async function resolveExistingV1Key(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<string> {
  const legacyKey = await readClinicSqliteKey();
  assertClinicSqliteKeyScope(scope);
  if (!legacyKey) {
    throw new Error(
      "Encrypted clinic database key is missing. The file was left in place.",
    );
  }
  await persistClinicSqliteEncryptionBinding(
    scope.customerId,
    scope.operatorId,
    dbName,
    "v1",
  );
  assertClinicSqliteKeyScope(scope);
  return legacyKey;
}

/**
 * Selects the SQLCipher key from persisted encryption-version metadata.
 * Version is never inferred from an encrypted SQLite header alone.
 */
export async function resolveClinicSqliteEncryptionKey(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<string> {
  assertClinicSqliteKeyScope(scope);
  recoverClinicSqliteMigration(clinicSqliteFileUri(dbName));
  const inspection = inspectBoundClinicSqliteArtifacts(dbName);
  assertArtifactsReady(inspection);

  const binding = await readClinicSqliteEncryptionBinding(
    scope.customerId,
    scope.operatorId,
  );
  assertClinicSqliteKeyScope(scope);
  if (binding && binding.dbName !== dbName) {
    throw new Error(
      "Clinic database encryption metadata does not match the verified filename.",
    );
  }

  const existingFile =
    inspection.main === "present" || inspection.leftoverPresent;
  if (!existingFile && inspection.allConfirmedAbsent) {
    await cancelPendingClinicSqliteKeyDeletes(
      scope.customerId,
      scope.operatorId,
      dbName,
    );
    assertClinicSqliteKeyScope(scope);
    await cancelPendingClinicSqliteDeletes(
      scope.customerId,
      scope.operatorId,
      dbName,
    );
    assertClinicSqliteKeyScope(scope);
    if (binding) {
      await deleteClinicSqliteEncryptionBinding(
        scope.customerId,
        scope.operatorId,
      );
      assertClinicSqliteKeyScope(scope);
    }
    return resolveNewDatabaseKey(dbName, scope);
  }

  if (!existingFile) {
    throw new Error(
      "Clinic database files could not be inspected. The file was left in place.",
    );
  }

  return resolveExistingClinicSqliteKey(dbName, scope, inspection, binding, {
    resolveV2: resolveExistingV2Key,
    resolveV1: resolveExistingV1Key,
  });
}
