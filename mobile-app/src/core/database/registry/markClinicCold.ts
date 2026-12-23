import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

/**
 * Marks a clinic cold after demotion. Clears lastSuccessfulSyncAt so offline
 * enter requires a fresh online first-sync into the recreated file.
 */
export async function markClinicCold(customerId: string): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  const entry = state.clinics[id];
  if (!entry) {
    return;
  }

  entry.isWarm = false;
  entry.lastSuccessfulSyncAt = null;
  state.clinics[id] = entry;
  if (state.activeCustomerId === id) {
    state.activeCustomerId = null;
  }
  await saveClinicRegistry(state);
}
