import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

export async function markClinicSynced(
  customerId: string,
  syncedAt = new Date(),
  syncScope?: string | null,
  scopeVersion?: number | null,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  const entry = state.clinics[id];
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
  state.clinics[id] = entry;
  await saveClinicRegistry(state);
}
