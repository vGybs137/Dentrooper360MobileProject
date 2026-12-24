import { hydrateAuthStore, useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import { clearClinicRefreshToken } from "../vault/clearClinicRefreshToken";
import { clearProviderSession } from "../vault/clearProviderSession";
import { clearRefreshTokenSecurely } from "../vault/clearRefreshTokenSecurely";

import { shouldDiscardStaleRefresh } from "./shouldDiscardStaleRefresh";

/**
 * Caller already holds the session write lock. The device session is gone, and
 * provider sessions are bound to it, so the clinic's provider session goes too.
 */
export async function clearSessionWithinLock(options?: {
  capturedCustomerId?: string | null;
}): Promise<void> {
  await hydrateAuthStore();
  const customerId = useAuthStore.getState().customerId;
  if (shouldDiscardStaleRefresh(customerId, options?.capturedCustomerId)) {
    return;
  }

  await clearRefreshTokenSecurely();
  if (customerId) {
    await clearClinicRefreshToken(customerId);
    await clearProviderSession(customerId);
  }
  useProviderSessionStore.getState().clearSession();
  useAuthStore.getState().clearSession();
}
