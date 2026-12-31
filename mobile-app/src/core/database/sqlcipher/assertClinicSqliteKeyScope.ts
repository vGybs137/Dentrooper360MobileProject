import { readActiveOperatorScope } from "../readActiveOperatorScope";
import type { ActiveOperatorScope } from "../readActiveOperatorScope";
import { sameOperatorScope } from "../sameOperatorScope";

/**
 * Key retrieval is authorized only for the live captured session.
 * A stale generation must not obtain another operator's key material.
 */
export function assertClinicSqliteKeyScope(
  captured: ActiveOperatorScope,
): void {
  if (!sameOperatorScope(captured, readActiveOperatorScope())) {
    throw new Error(
      "Clinic database key retrieval was discarded after the operator session changed.",
    );
  }
}
