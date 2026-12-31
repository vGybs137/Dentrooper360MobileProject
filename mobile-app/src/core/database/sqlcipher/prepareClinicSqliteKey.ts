import { assertOperatorClinicDbName } from "../assertOperatorClinicDbName";
import { clinicSqliteFileUri } from "../clinicSqliteFileUri";
import type { ActiveOperatorScope } from "../readActiveOperatorScope";

import { assertClinicSqliteKeyScope } from "./assertClinicSqliteKeyScope";
import { readClinicSqliteFileHeader } from "./clinicSqliteFileProbe";
import { getOrCreateClinicSqliteOperatorKey } from "./getOrCreateClinicSqliteOperatorKey";
import { readClinicSqliteKey } from "./readClinicSqliteKey";
import { readClinicSqliteOperatorKey } from "./readClinicSqliteOperatorKey";
import { recoverClinicSqliteMigration } from "./recoverClinicSqliteMigration";
import { isPlaintextSqliteHeader } from "./sqliteHeader";

/**
 * Returns the SQLCipher key for one verified operator database.
 * Existing encrypted files never receive a replacement key. Plaintext files
 * are not opened. Legacy v1 keys open only existing P1-05 operator files.
 */
export async function prepareClinicSqliteKey(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<string> {
  assertClinicSqliteKeyScope(scope);
  const verifiedName = assertOperatorClinicDbName(
    scope.customerId,
    scope.operatorId,
    dbName,
  );

  recoverClinicSqliteMigration(clinicSqliteFileUri(verifiedName));
  const header = readClinicSqliteFileHeader(verifiedName);

  if (!header) {
    const created = await getOrCreateClinicSqliteOperatorKey(
      scope.customerId,
      scope.operatorId,
    );
    assertClinicSqliteKeyScope(scope);
    return created;
  }

  if (isPlaintextSqliteHeader(header)) {
    throw new Error(
      "Refusing to open a plaintext clinic database. Encryption is required.",
    );
  }

  const operatorKey = await readClinicSqliteOperatorKey(
    scope.customerId,
    scope.operatorId,
  );
  assertClinicSqliteKeyScope(scope);
  if (operatorKey) {
    return operatorKey;
  }

  const legacyKey = await readClinicSqliteKey();
  assertClinicSqliteKeyScope(scope);
  if (legacyKey) {
    return legacyKey;
  }

  throw new Error(
    "Encrypted clinic database key is missing. The file was left in place.",
  );
}
