import type { ActiveOperatorScope } from "../readActiveOperatorScope";

import { assertClinicSqliteKeyScope } from "./assertClinicSqliteKeyScope";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { readClinicSqliteKey } from "./readClinicSqliteKey";
import { readClinicSqliteOperatorKey } from "./readClinicSqliteOperatorKey";
import { readClinicSqliteOperatorKeyIndex } from "./readClinicSqliteOperatorKeyIndex";

export type UnboundClinicSqliteKeyChoice =
  | { kind: "v2" }
  | { kind: "v1" }
  | { kind: "missing-v2" }
  | { kind: "unknown" };

/**
 * Classifies an existing operator file that has no persisted encryption version.
 * Encrypted SQLite headers are not used as version evidence.
 */
export async function classifyUnboundClinicSqliteKey(
  scope: ActiveOperatorScope,
): Promise<UnboundClinicSqliteKeyChoice> {
  const operatorKey = await readClinicSqliteOperatorKey(
    scope.customerId,
    scope.operatorId,
  );
  assertClinicSqliteKeyScope(scope);
  if (operatorKey) {
    return { kind: "v2" };
  }

  const keyName = clinicSqliteOperatorKeyName(
    scope.customerId,
    scope.operatorId,
  );
  const index = await readClinicSqliteOperatorKeyIndex();
  assertClinicSqliteKeyScope(scope);
  if (index.includes(keyName)) {
    return { kind: "missing-v2" };
  }

  const legacyKey = await readClinicSqliteKey();
  assertClinicSqliteKeyScope(scope);
  if (legacyKey) {
    return { kind: "v1" };
  }

  return { kind: "unknown" };
}
