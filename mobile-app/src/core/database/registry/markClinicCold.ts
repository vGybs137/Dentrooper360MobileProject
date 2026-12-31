import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

/**
 * Marks a clinic cold after demotion. Clears lastSuccessfulSyncAt so offline
 * enter requires a fresh online first-sync into the recreated file.
 */
export async function markClinicCold(
  customerId: string,
  operatorId?: string | null,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  const storeKey = operatorStoreKey(id, operatorId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  const key = storeKey && state.clinics[storeKey] ? storeKey : id;
  const entry = state.clinics[key];
  if (!entry) {
    return;
  }

  entry.isWarm = false;
  entry.lastSuccessfulSyncAt = null;
  state.clinics[key] = entry;
  if (
    state.activeCustomerId === id &&
    (!operatorId ||
      canonicalOperatorId(state.activeOperatorId) ===
        canonicalOperatorId(operatorId))
  ) {
    state.activeCustomerId = null;
    state.activeOperatorId = null;
  }
  await saveClinicRegistry(state);
}
