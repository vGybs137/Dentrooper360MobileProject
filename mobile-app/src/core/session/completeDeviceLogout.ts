import { clinicDatabaseManager } from "@/core/database";
import {
  clearLogoutPending,
  markLogoutPending,
  useAuthStore,
} from "@/core/security";
import {
  cancelRequestSync,
  stopConnectivitySync,
  stopPeriodicSync,
  synchronize,
} from "@/core/sync";

import { clearUserRuntimeState } from "./clearUserRuntimeState";
import { stopTokenRefreshService } from "./refresh/tokenRefresh";
import { wipeStoredDeviceCredentials } from "./wipeStoredDeviceCredentials";

/**
 * Logout already set the in-memory flag. Marker first, then sync, then the vault.
 * Local deletion always runs. The marker is removed only after that deletion.
 */
export async function completeDeviceLogout(): Promise<void> {
  try {
    await markLogoutPending();
  } catch {
    // A missing marker weakens crash recovery. The wipe still runs.
  }

  cancelRequestSync();
  stopPeriodicSync();
  stopConnectivitySync();
  stopTokenRefreshService();

  const customerId = useAuthStore.getState().customerId;
  if (customerId) {
    try {
      await synchronize(customerId);
    } catch {
      // Signing out does not wait on sync.
    }
  }

  try {
    await clinicDatabaseManager.releaseOpenDatabases();
  } catch {
    // Closing a handle must not keep credentials on the device.
  }

  await wipeStoredDeviceCredentials();

  try {
    await clearLogoutPending();
  } catch {
    // The next launch repeats the wipe while the marker remains.
  }

  try {
    clearUserRuntimeState();
  } catch {
    // Credentials are already gone. A cache clear must not undo that.
  }
}
