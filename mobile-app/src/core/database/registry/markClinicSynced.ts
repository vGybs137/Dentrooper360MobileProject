import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { lookupClinicRegistryEntry } from "./lookupClinicRegistryEntry";
import { mutateClinicRegistry } from "./mutateClinicRegistry";

export async function markClinicSynced(
  customerId: string,
  syncedAt = new Date(),
  syncScope?: string | null,
  scopeVersion?: number | null,
  operatorId?: string | null,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  const resolvedOperatorId = canonicalOperatorId(operatorId);
  if (!id || !resolvedOperatorId) {
    return;
  }

  const current = await lookupClinicRegistryEntry(id, resolvedOperatorId);
  const storeKey = operatorStoreKey(id, resolvedOperatorId);
  if (!current || !storeKey) {
    return;
  }

  await mutateClinicRegistry((state) => {
    const entry = state.clinics[storeKey];
    if (!entry || entry.operatorId !== resolvedOperatorId) {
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
  });
}
