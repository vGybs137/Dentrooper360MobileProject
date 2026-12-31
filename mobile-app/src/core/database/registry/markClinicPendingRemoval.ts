import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { registryEntriesForCustomer } from "./registryEntriesForCustomer";
import { saveClinicRegistry } from "./saveClinicRegistry";

export async function markClinicPendingRemoval(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  const entries = registryEntriesForCustomer(state, id);
  if (entries.length === 0) {
    return;
  }

  for (const [key, entry] of entries) {
    state.clinics[key] = { ...entry, pendingRemoval: true };
  }
  await saveClinicRegistry(state);
}
