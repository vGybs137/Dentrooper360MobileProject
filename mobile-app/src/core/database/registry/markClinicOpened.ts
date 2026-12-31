import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { mutateClinicRegistry } from "./mutateClinicRegistry";

export async function markClinicOpened(
  customerId: string,
  operatorId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  const resolvedOperatorId = canonicalOperatorId(operatorId);
  const storeKey = operatorStoreKey(id, resolvedOperatorId);
  if (!id || !resolvedOperatorId || !storeKey) {
    return;
  }

  await mutateClinicRegistry((state) => {
    const entry = state.clinics[storeKey];
    if (!entry || entry.operatorId !== resolvedOperatorId) {
      return;
    }

    entry.lastOpenedAt = new Date().toISOString();
    entry.isWarm = true;
    state.activeCustomerId = id;
    state.activeOperatorId = resolvedOperatorId;
    state.clinics[storeKey] = entry;
  });
}
