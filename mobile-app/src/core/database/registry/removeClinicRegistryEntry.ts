import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { mutateClinicRegistry } from "./mutateClinicRegistry";

/**
 * Removes pairing metadata and, when named, one operator store row.
 * Other operators' clinical rows stay until that operator is in scope.
 */
export async function removeClinicRegistryEntry(
  customerId: string,
  operatorId?: string | null,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const resolvedOperatorId = canonicalOperatorId(operatorId);
  await mutateClinicRegistry((state) => {
    delete state.clinics[id];
    if (resolvedOperatorId) {
      const storeKey = operatorStoreKey(id, resolvedOperatorId);
      if (storeKey) {
        delete state.clinics[storeKey];
      }
    }
    if (
      state.activeCustomerId === id &&
      (!resolvedOperatorId ||
        canonicalOperatorId(state.activeOperatorId) === resolvedOperatorId)
    ) {
      state.activeCustomerId = null;
      state.activeOperatorId = null;
    }
  });
}
