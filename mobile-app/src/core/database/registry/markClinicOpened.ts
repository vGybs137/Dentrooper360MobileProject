import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { readActiveOperatorScope } from "../readActiveOperatorScope";
import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

export async function markClinicOpened(customerId: string): Promise<void> {
  const id = canonicalCustomerId(customerId);
  const scope = readActiveOperatorScope();
  const operatorId =
    scope && scope.customerId === id ? scope.operatorId : null;
  const storeKey = operatorStoreKey(id, operatorId);
  if (!id || !storeKey) {
    return;
  }

  const state = await loadClinicRegistry();
  const entry = state.clinics[storeKey];
  if (!entry) {
    return;
  }

  entry.lastOpenedAt = new Date().toISOString();
  entry.isWarm = true;
  state.activeCustomerId = id;
  state.activeOperatorId = canonicalOperatorId(operatorId);
  state.clinics[storeKey] = entry;
  await saveClinicRegistry(state);
}
