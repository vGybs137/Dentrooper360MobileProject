import { assertOperatorClinicDbName } from "../assertOperatorClinicDbName";
import { operatorStoreKey } from "../operatorStoreKey";
import type { ActiveOperatorScope } from "../readActiveOperatorScope";
import {
  withOperatorClinicLifecycleLock,
  type OperatorClinicLifecycleLease,
} from "../withOperatorClinicLifecycleLock";

import { assertClinicSqliteKeyScope } from "./assertClinicSqliteKeyScope";
import { resolveClinicSqliteEncryptionKey } from "./resolveClinicSqliteEncryptionKey";

/**
 * Returns the SQLCipher key for one verified operator database.
 * Existing encrypted files never receive a replacement key. Plaintext files
 * are not opened. Legacy v1 keys open only operator files classified as v1.
 * Definitive encryption-version metadata is persisted after a successful open.
 */
export async function prepareClinicSqliteKey(
  dbName: string,
  scope: ActiveOperatorScope,
  lease?: OperatorClinicLifecycleLease,
): Promise<string> {
  assertClinicSqliteKeyScope(scope);
  const verifiedName = assertOperatorClinicDbName(
    scope.customerId,
    scope.operatorId,
    dbName,
  );
  const storeKey = operatorStoreKey(scope.customerId, scope.operatorId);
  if (!storeKey) {
    throw new Error(
      "customerId and operatorId are required to open a clinic database.",
    );
  }

  return withOperatorClinicLifecycleLock(
    storeKey,
    async () => {
      assertClinicSqliteKeyScope(scope);
      const key = await resolveClinicSqliteEncryptionKey(verifiedName, scope);
      assertClinicSqliteKeyScope(scope);
      return key;
    },
    lease,
  );
}
