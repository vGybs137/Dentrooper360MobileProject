import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { registryEntriesForCustomer } from "./registryEntriesForCustomer";
import { saveClinicRegistry } from "./saveClinicRegistry";

export async function removeClinicRegistryEntry(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  for (const [key] of registryEntriesForCustomer(state, id)) {
    delete state.clinics[key];
  }
  if (state.activeCustomerId === id) {
    state.activeCustomerId = null;
    state.activeOperatorId = null;
  }
  await saveClinicRegistry(state);
}
