import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { readActiveOperatorScope } from "../readActiveOperatorScope";
import type { ClinicRegistryEntry } from "./clinicRegistry.types";
import { loadClinicRegistry } from "./loadClinicRegistry";

/** Finds the operator-scoped row when identity is known, otherwise the clinic row. */
export async function lookupClinicRegistryEntry(
  customerId: string,
  operatorId?: string | null,
): Promise<ClinicRegistryEntry | null> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }

  const scope = readActiveOperatorScope();
  const resolvedOperatorId =
    canonicalOperatorId(operatorId) ??
    (scope?.customerId === id ? scope.operatorId : null);
  const state = await loadClinicRegistry();
  const storeKey = operatorStoreKey(id, resolvedOperatorId);
  if (storeKey && state.clinics[storeKey]) {
    return state.clinics[storeKey];
  }

  return state.clinics[id] ?? null;
}
