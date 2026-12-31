import type { OpenClinicHandle } from "./openClinicHandle.types";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { sameOperatorScope } from "./sameOperatorScope";

/** Returns the warm handle that belongs to the captured demotion target. */
export function readDemoteTargetHandle(
  openDatabases: Map<string, OpenClinicHandle>,
  captured: ActiveOperatorScope,
  targetKey: string,
  customerId: string,
  operatorId: string,
): OpenClinicHandle | null {
  const handle = openDatabases.get(targetKey);
  if (!handle) {
    return null;
  }
  if (
    handle.scope.customerId !== customerId ||
    handle.scope.operatorId !== operatorId ||
    !sameOperatorScope(handle.scope, captured)
  ) {
    return null;
  }
  return handle;
}
