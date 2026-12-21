import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

export async function removeClinicRegistryEntry(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  delete state.clinics[id];
  if (state.activeCustomerId === id) {
    state.activeCustomerId = null;
  }
  await saveClinicRegistry(state);
}
