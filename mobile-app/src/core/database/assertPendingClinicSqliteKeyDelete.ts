import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";
import { clinicSqliteOperatorKeyName } from "./sqlcipher/clinicSqliteOperatorKeyName";

/** Rejects a recovery record whose filename or operator identity is not deterministic. */
export function assertPendingClinicSqliteKeyDelete(
  entry: PendingClinicSqliteKeyDelete,
): PendingClinicSqliteKeyDelete {
  const customerId = canonicalCustomerId(entry.customerId);
  const operatorId = canonicalOperatorId(entry.operatorId);
  if (!customerId || !operatorId) {
    throw new Error(
      "Pending clinic key deletion is missing a verified operator identity.",
    );
  }

  const dbName = assertOperatorClinicDbName(
    customerId,
    operatorId,
    entry.dbName,
  );
  clinicSqliteOperatorKeyName(customerId, operatorId);
  const incarnation = entry.incarnation.trim();
  if (!incarnation) {
    throw new Error(
      "Pending clinic key deletion is missing lifecycle incarnation metadata.",
    );
  }

  return { customerId, operatorId, dbName, incarnation };
}
