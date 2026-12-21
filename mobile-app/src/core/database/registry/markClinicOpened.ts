import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

export async function markClinicOpened(customerId: string): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  const entry = state.clinics[id];
  if (!entry) {
    return;
  }

  entry.lastOpenedAt = new Date().toISOString();
  entry.isWarm = true;
  state.activeCustomerId = id;
  state.clinics[id] = entry;
  await saveClinicRegistry(state);
}
