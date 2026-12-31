import { canonicalCustomerId } from "@/shared";

import { mutateClinicRegistry } from "./mutateClinicRegistry";
import { registryEntriesForCustomer } from "./registryEntriesForCustomer";

/** A new pair of this clinic cancels a wipe that has not finished. */
export async function clearClinicPendingRemoval(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  await mutateClinicRegistry((state) => {
    for (const [key, entry] of registryEntriesForCustomer(state, id)) {
      if (entry.pendingRemoval === true) {
        state.clinics[key] = { ...entry, pendingRemoval: false };
      }
    }
  });
}
