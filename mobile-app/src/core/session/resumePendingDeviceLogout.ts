import { clinicDatabaseManager } from "@/core/database";
import {
  clearLogoutPending,
  isLogoutPending,
  resumePendingLogout,
  useAuthStore,
} from "@/core/security";
import { stopConnectivitySync, stopPeriodicSync } from "@/core/sync";

import { clearUserRuntimeState } from "./clearUserRuntimeState";
import { stopTokenRefreshService } from "./refresh/tokenRefresh";
import { wipeStoredDeviceCredentials } from "./wipeStoredDeviceCredentials";

/**
 * Finishes a logout that died before the vault was empty.
 * Returns true when restore must not mint a session.
 */
export async function resumePendingDeviceLogout(): Promise<boolean> {
  let pending = false;
  try {
    pending = await isLogoutPending();
  } catch {
    return false;
  }

  return resumePendingLogout({
    pending,
    logoutInProgress: useAuthStore.getState().logoutInProgress,
    begin: () => {
      useAuthStore.getState().beginLogout();
    },
    end: () => {
      useAuthStore.getState().endLogout();
    },
    wipe: async () => {
      stopPeriodicSync();
      stopConnectivitySync();
      stopTokenRefreshService();
      try {
        await clinicDatabaseManager.releaseOpenDatabases();
      } catch {
        // Continue deleting credentials.
      }
      await wipeStoredDeviceCredentials();
      try {
        clearUserRuntimeState();
      } catch {
        // The vault wipe is the part that has to finish.
      }
    },
    clearMarker: clearLogoutPending,
  });
}
