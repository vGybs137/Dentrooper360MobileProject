import type { ActiveOperatorScope } from "./readActiveOperatorScope";

/** True when two captured clinical scopes still name the same live session. */
export function sameOperatorScope(
  captured: ActiveOperatorScope,
  current: ActiveOperatorScope | null,
): boolean {
  return (
    current != null &&
    current.customerId === captured.customerId &&
    current.operatorId === captured.operatorId &&
    current.storeKey === captured.storeKey &&
    current.sessionEpoch === captured.sessionEpoch &&
    current.generation === captured.generation &&
    current.scopeKey === captured.scopeKey
  );
}
