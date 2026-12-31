import { canonicalCustomerId } from "@/shared";

import { mutateClinicRegistry } from "./mutateClinicRegistry";
import { registryEntriesForCustomer } from "./registryEntriesForCustomer";

export async function markClinicPendingRemoval(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  await mutateClinicRegistry((state) => {
    for (const [key, entry] of registryEntriesForCustomer(state, id)) {
      state.clinics[key] = { ...entry, pendingRemoval: true };
    }
  });
}
