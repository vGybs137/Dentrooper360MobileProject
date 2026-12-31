import { assertOperatorClinicDbName } from "../assertOperatorClinicDbName";
import type { ActiveOperatorScope } from "../readActiveOperatorScope";

import { assertClinicSqliteKeyScope } from "./assertClinicSqliteKeyScope";
import { classifyUnboundClinicSqliteKey } from "./classifyUnboundClinicSqliteKey";
import { persistClinicSqliteEncryptionBinding } from "./persistClinicSqliteEncryptionBinding";
import { readClinicSqliteEncryptionBinding } from "./readClinicSqliteEncryptionBinding";

/**
 * Persists encryption provenance only after a successful open.
 * Unbound legacy v1 files stay unclassified until decryption succeeds.
 */
export async function confirmClinicSqliteEncryptionBindingAfterOpen(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<void> {
  const verifiedName = assertOperatorClinicDbName(
    scope.customerId,
    scope.operatorId,
    dbName,
  );
  assertClinicSqliteKeyScope(scope);
  const existing = await readClinicSqliteEncryptionBinding(
    scope.customerId,
    scope.operatorId,
  );
  assertClinicSqliteKeyScope(scope);
  if (existing) {
    if (existing.dbName !== verifiedName) {
      throw new Error(
        "Clinic database encryption metadata does not match the verified filename.",
      );
    }
    return;
  }

  const unbound = await classifyUnboundClinicSqliteKey(scope);
  assertClinicSqliteKeyScope(scope);
  if (unbound.kind === "v2") {
    await persistClinicSqliteEncryptionBinding(
      scope.customerId,
      scope.operatorId,
      verifiedName,
      "v2",
    );
    return;
  }
  if (unbound.kind === "v1") {
    await persistClinicSqliteEncryptionBinding(
      scope.customerId,
      scope.operatorId,
      verifiedName,
      "v1",
    );
    return;
  }
  if (unbound.kind === "missing-v2") {
    throw new Error(
      "Encrypted clinic database key is missing. The file was left in place.",
    );
  }
}
