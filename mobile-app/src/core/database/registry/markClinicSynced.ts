import { canonicalCustomerId } from "@/shared";

import { lookupClinicRegistryEntry } from "./lookupClinicRegistryEntry";
import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";
import { operatorStoreKey } from "../operatorStoreKey";

export async function markClinicSynced(
  customerId: string,
  syncedAt = new Date(),
  syncScope?: string | null,
  scopeVersion?: number | null,
  operatorId?: string | null,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const current = await lookupClinicRegistryEntry(id, operatorId);
  const storeKey = operatorStoreKey(id, operatorId ?? current?.operatorId);
  if (!current || !storeKey) {
    return;
  }

  const state = await loadClinicRegistry();
  const entry = state.clinics[storeKey];
  if (!entry) {
    return;
  }

  entry.lastSuccessfulSyncAt = syncedAt.toISOString();
  if (syncScope !== undefined) {
    entry.syncScope = syncScope;
  }
  if (scopeVersion !== undefined) {
    entry.scopeVersion = scopeVersion;
  }
  state.clinics[storeKey] = entry;
  await saveClinicRegistry(state);
}
