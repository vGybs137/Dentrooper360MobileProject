import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import type { ClinicRegistryEntry } from "./clinicRegistry.types";
import { loadClinicRegistry } from "./loadClinicRegistry";

/**
 * Finds a pairing row when `operatorId` is null, otherwise the operator-scoped
 * clinical row. Never falls back from one identity to the other.
 */
export async function lookupClinicRegistryEntry(
  customerId: string,
  operatorId: string | null,
): Promise<ClinicRegistryEntry | null> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }

  const state = await loadClinicRegistry();
  if (operatorId === null) {
    return state.clinics[id] ?? null;
  }

  const resolvedOperatorId = canonicalOperatorId(operatorId);
  const storeKey = operatorStoreKey(id, resolvedOperatorId);
  if (!storeKey) {
    return null;
  }

  return state.clinics[storeKey] ?? null;
}
