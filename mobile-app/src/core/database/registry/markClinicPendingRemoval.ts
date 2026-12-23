import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

export async function markClinicPendingRemoval(
  customerId: string,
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

  state.clinics[id] = { ...entry, pendingRemoval: true };
  await saveClinicRegistry(state);
}
