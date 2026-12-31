import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { mutateClinicRegistry } from "./mutateClinicRegistry";

/**
 * Marks a clinic cold after demotion. Clears lastSuccessfulSyncAt so offline
 * enter requires a fresh online first-sync into the recreated file.
 */
export async function markClinicCold(
  customerId: string,
  operatorId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  const resolvedOperatorId = canonicalOperatorId(operatorId);
  const storeKey = operatorStoreKey(id, resolvedOperatorId);
  if (!id || !resolvedOperatorId || !storeKey) {
    return;
  }

  await mutateClinicRegistry((state) => {
    const entry = state.clinics[storeKey];
    if (!entry || entry.operatorId !== resolvedOperatorId) {
      return;
    }

    entry.isWarm = false;
    entry.lastSuccessfulSyncAt = null;
    state.clinics[storeKey] = entry;
    if (
      state.activeCustomerId === id &&
      canonicalOperatorId(state.activeOperatorId) === resolvedOperatorId
    ) {
      state.activeCustomerId = null;
      state.activeOperatorId = null;
    }
  });
}
