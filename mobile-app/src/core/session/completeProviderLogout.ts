import { clinicDatabaseManager, waitForClinicSyncIdle } from "@/core/database";
import {
  clearLogoutPending,
  clearPendingProviderRevocation,
  forgetProviderSession,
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
} from "@/core/sync";

import { beginClinicalLogoutBarrier } from "./beginClinicalLogoutBarrier";
import { clearUserRuntimeState } from "./clearUserRuntimeState";
import { stopTokenRefreshService } from "./refresh/tokenRefresh";

/**
 * Seals clinical access immediately, then revokes the provider session and
 * deletes local credentials. Pending work stays in the original operator file.
 * Device refresh, recovery and pairing state stay, so the next login needs no pairing.
 */
export async function completeProviderLogout(): Promise<void> {
  beginClinicalLogoutBarrier();
  cancelRequestSync();
  stopPeriodicSync();
  stopConnectivitySync();
  stopTokenRefreshService();
  try {
    await markLogoutPending();
  } catch {
    // A missing marker weakens crash recovery. The logout still runs.
  }

  await hydrateAuthStore();
  const customerId = useAuthStore.getState().customerId;
  const session =
    useProviderSessionStore.getState().session ??
    (customerId ? await readProviderSession(customerId) : null);

  await runProviderLogout({
    markPending: async () => {
      await markLogoutPending();
      if (session?.token && session.providerId && session.customerId) {
        await persistPendingProviderRevocation(session);
      }
    },
    stopSync: () => {
      cancelRequestSync();
      stopPeriodicSync();
      stopConnectivitySync();
      stopTokenRefreshService();
    },
    begin: () => {
      beginClinicalLogoutBarrier();
    },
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
