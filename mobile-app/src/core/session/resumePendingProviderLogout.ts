import { clinicDatabaseManager } from "@/core/database";

import { beginClinicalLogoutBarrier } from "./beginClinicalLogoutBarrier";
import {
  clearLogoutPending,
  clearPendingProviderRevocation,
  forgetProviderSession,
  hydrateAuthStore,
  isLogoutPending,
  persistPendingProviderRevocation,
  readProviderSession,
  resumePendingLogout,
  revokeProviderSessionBestEffort,
  useAuthStore,
  useProviderSessionStore,
} from "@/core/security";
import { stopConnectivitySync, stopPeriodicSync } from "@/core/sync";

import { clearUserRuntimeState } from "./clearUserRuntimeState";
import { retryPendingProviderRevocations } from "./retryPendingProviderRevocations";

/**
 * Finishes a provider logout that died before the provider session was deleted.
 * Returns true when a logout was pending or still running. Device credentials stay.
 */
export async function resumePendingProviderLogout(): Promise<boolean> {
  let pending = false;
  try {
    pending = await isLogoutPending();
  } catch {
    return false;
  }

  const logoutInProgress = useProviderSessionStore.getState().logoutInProgress;
  if (pending || logoutInProgress) {
    beginClinicalLogoutBarrier();
  }

  return resumePendingLogout({
    pending,
    logoutInProgress,
    begin: () => {
      beginClinicalLogoutBarrier();
    },
    end: () => {
      useProviderSessionStore.getState().endLogout();
    },
    wipe: async () => {
      stopPeriodicSync();
      stopConnectivitySync();
      await hydrateAuthStore();
      const customerId = useAuthStore.getState().customerId;
      const stored = customerId ? await readProviderSession(customerId) : null;
      if (stored) {
        await persistPendingProviderRevocation(stored);
      }
      const revoked = await revokeProviderSessionBestEffort(stored?.token);
      if (revoked && stored) {
        await clearPendingProviderRevocation({
          customerId: stored.customerId,
          providerId: stored.providerId,
          operatorId: stored.operatorId,
        });
      }
      await forgetProviderSession(customerId);
      try {
        await clinicDatabaseManager.releaseOpenDatabases();
      } catch {
        // Operator files stay on disk for a later authorized login.
      }
      try {
        clearUserRuntimeState();
      } catch {
        // The provider credential deletion is the part that has to finish.
      }
    },
    clearMarker: clearLogoutPending,
  }).finally(async () => {
    try {
      await retryPendingProviderRevocations();
    } catch {
      // The pending revocation record stays for the next online launch.
    }
  });
}
