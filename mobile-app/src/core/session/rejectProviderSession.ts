import {
  forgetProviderSession,
  readRequestCredentials,
  useAuthStore,
} from "@/core/security";
import { cancelRequestSync, stopConnectivitySync, stopPeriodicSync } from "@/core/sync";

import { clearUserRuntimeState } from "./clearUserRuntimeState";

/**
 * The server rejected the provider session a request was sent with (expired,
 * revoked, deactivated). Drops that provider locally so the app returns to the
 * password login; device credentials stay. A rejection from an earlier scope is
 * ignored so it cannot sign out a newer provider or another clinic.
 */
export async function rejectProviderSession(scopeKey: string): Promise<void> {
  if (readRequestCredentials().scopeKey !== scopeKey) {
    return;
  }

  cancelRequestSync();
  stopPeriodicSync();
  stopConnectivitySync();
  try {
    await forgetProviderSession(useAuthStore.getState().customerId);
    clearUserRuntimeState();
  } catch {
    // The next provider-session request fails the same way and retries this cleanup.
  }
}
