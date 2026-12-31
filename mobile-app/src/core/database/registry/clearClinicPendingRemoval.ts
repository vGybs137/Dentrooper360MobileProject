import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
import { registryEntriesForCustomer } from "./registryEntriesForCustomer";
import { saveClinicRegistry } from "./saveClinicRegistry";

/** A new pair of this clinic cancels a wipe that has not finished. */
export async function clearClinicPendingRemoval(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const state = await loadClinicRegistry();
  let changed = false;
  for (const [key, entry] of registryEntriesForCustomer(state, id)) {
    if (entry.pendingRemoval === true) {
      state.clinics[key] = { ...entry, pendingRemoval: false };
      changed = true;
    }
  }

  if (changed) {
    await saveClinicRegistry(state);
  }
}
