import { clinicDatabaseManager, waitForClinicSyncIdle } from "@/core/database";
import {
  clearLogoutPending,
  clearPendingProviderRevocation,
  forgetProviderSession,
  hasActiveProviderSession,
  hydrateAuthStore,
  markLogoutPending,
  persistPendingProviderRevocation,
  readProviderSession,
  revokeProviderSessionBestEffort,
  runProviderLogout,
  useAuthStore,
  useProviderSessionStore,
} from "@/core/security";
import {
  cancelRequestSync,
  stopConnectivitySync,
  stopPeriodicSync,
  synchronize,
} from "@/core/sync";

import { clearUserRuntimeState } from "./clearUserRuntimeState";
import { stopTokenRefreshService } from "./refresh/tokenRefresh";

/**
 * Marker first, then a final sync, then provider revocation and local deletion.
 * Device refresh, recovery and pairing state stay, so the next login needs no pairing.
 */
export async function completeProviderLogout(): Promise<void> {
  await hydrateAuthStore();
  const customerId = useAuthStore.getState().customerId;
  const session =
    useProviderSessionStore.getState().session ??
    (customerId ? await readProviderSession(customerId) : null);

  await runProviderLogout({
    markPending: markLogoutPending,
    stopSync: () => {
      cancelRequestSync();
      stopPeriodicSync();
      stopConnectivitySync();
      stopTokenRefreshService();
    },
    finalSync: async () => {
      if (customerId && hasActiveProviderSession()) {
        await synchronize(customerId);
      }
    },
    begin: () => useProviderSessionStore.getState().beginLogout(),
    waitForSyncIdle: async () => {
      if (customerId) {
        await waitForClinicSyncIdle(customerId);
      }
    },
    revoke: async () => {
      if (session?.token && session.providerId && session.customerId) {
        await persistPendingProviderRevocation(session);
      }
      const revoked = await revokeProviderSessionBestEffort(session?.token);
      if (revoked && session?.customerId && session.operatorId) {
        await clearPendingProviderRevocation({
          customerId: session.customerId,
          providerId: session.providerId,
          operatorId: session.operatorId,
        });
      }
    },
    clearLocal: async () => {
      await forgetProviderSession(customerId);
      try {
        await clinicDatabaseManager.releaseOpenDatabases();
      } catch {
        // The operator store files stay on disk for that operator's later login.
      }
      try {
        clearUserRuntimeState();
      } catch {
        // The provider credential is already gone. A cache clear must not undo that.
      }
    },
    clearMarker: clearLogoutPending,
    end: () => useProviderSessionStore.getState().endLogout(),
  });
}
