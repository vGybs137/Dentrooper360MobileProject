import {
  hasActiveProviderSession,
  readRequestCredentials,
  useAuthStore,
  useProviderSessionStore,
} from "@/core/security";
import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "./operatorStoreKey";

export type ActiveOperatorScope = {
  customerId: string;
  operatorId: string;
  storeKey: string;
  sessionEpoch: number;
  generation: number;
  scopeKey: string;
};

/**
 * Live authenticated customer/operator scope for clinical database access and
 * synchronization. Returns null during logout, invalidation or incomplete identity.
 */
export function readActiveOperatorScope(): ActiveOperatorScope | null {
  const auth = useAuthStore.getState();
  const provider = useProviderSessionStore.getState();
  if (auth.logoutInProgress || provider.logoutInProgress) {
    return null;
  }
  if (!hasActiveProviderSession()) {
    return null;
  }

  const customerId = canonicalCustomerId(auth.customerId);
  const operatorId = canonicalOperatorId(auth.user?.operatorId);
  const storeKey = operatorStoreKey(customerId, operatorId);
  if (!customerId || !operatorId || !storeKey) {
    return null;
  }

  return {
    customerId,
    operatorId,
    storeKey,
    sessionEpoch: auth.sessionEpoch,
    generation: provider.generation,
    scopeKey: readRequestCredentials().scopeKey,
  };
}
