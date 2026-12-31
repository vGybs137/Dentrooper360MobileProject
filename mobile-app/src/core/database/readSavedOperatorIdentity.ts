import { useAuthStore } from "@/core/security";
import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "./operatorStoreKey";

export type SavedOperatorIdentity = {
  customerId: string;
  operatorId: string;
  storeKey: string;
};

/**
 * Saved customer/operator identity used for registry discovery and restoration.
 * This is not clinical-database authorization.
 */
export function readSavedOperatorIdentity(): SavedOperatorIdentity | null {
  const auth = useAuthStore.getState();
  if (auth.logoutInProgress) {
    return null;
  }

  const customerId = canonicalCustomerId(auth.customerId);
  const operatorId = canonicalOperatorId(auth.user?.operatorId);
  const storeKey = operatorStoreKey(customerId, operatorId);
  if (!customerId || !operatorId || !storeKey) {
    return null;
  }

  return { customerId, operatorId, storeKey };
}
