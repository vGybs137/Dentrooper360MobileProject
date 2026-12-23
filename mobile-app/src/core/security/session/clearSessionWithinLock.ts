import { hydrateAuthStore, useAuthStore } from "../state/authStore";
import { clearRefreshTokenSecurely } from "../vault/clearRefreshTokenSecurely";

import { shouldDiscardStaleRefresh } from "./shouldDiscardStaleRefresh";

/** Caller already holds the session write lock. */
export async function clearSessionWithinLock(options?: {
  capturedCustomerId?: string | null;
}): Promise<void> {
  await hydrateAuthStore();
  if (
    shouldDiscardStaleRefresh(
      useAuthStore.getState().customerId,
      options?.capturedCustomerId,
    )
  ) {
    return;
  }

  await clearRefreshTokenSecurely();
  useAuthStore.getState().clearSession();
}
