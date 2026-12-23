import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";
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
  const entry = state.clinics[id];
  if (!entry || entry.pendingRemoval !== true) {
    return;
  }

  state.clinics[id] = { ...entry, pendingRemoval: false };
  await saveClinicRegistry(state);
}
