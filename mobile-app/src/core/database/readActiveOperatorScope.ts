import { useAuthStore } from "@/core/security";
import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "./operatorStoreKey";

export type ActiveOperatorScope = {
  customerId: string;
  operatorId: string;
  storeKey: string;
};

/** Current signed-in customer/operator pair, or null when identity is incomplete. */
export function readActiveOperatorScope(): ActiveOperatorScope | null {
  const auth = useAuthStore.getState();
  const customerId = canonicalCustomerId(auth.customerId);
  const operatorId = canonicalOperatorId(auth.user?.operatorId);
  const storeKey = operatorStoreKey(customerId, operatorId);
  if (!customerId || !operatorId || !storeKey) {
    return null;
  }

  return { customerId, operatorId, storeKey };
}
