import { canonicalCustomerId } from "@/helpers/auth/customerId";
import { withSessionWriteLock } from "@/helpers/auth/sessionLock";
import { loadClinicRegistry } from "@/database/ClinicRegistry";
import { clinicDatabaseManager } from "@/database/ClinicDatabaseManager";
import { synchronize } from "@/database/synchronize";
import { cancelRequestSync } from "@/helpers/sync/requestSync";
import {
  clearLogoutPending,
  isLogoutPending,
  markLogoutPending,
} from "@/security/session/logoutPending";
import { revokeRefreshTokenBestEffort } from "@/security/session/revokeRefreshToken";
import { clearSessionWithinLock } from "@/security/session/sessionVault";
import { clearClinicRefreshToken, readClinicRefreshToken } from "@/security/vault/clinicRefreshTokenVault";
import { readStoredRefreshToken } from "@/security/vault/refreshTokenVault";
import { stopConnectivitySync } from "@/services/connectivitySync";
import { stopPeriodicSync } from "@/services/periodicSync";
import { stopTokenRefreshService } from "@/services/tokenRefresh";
import { clearUserRuntimeState } from "@/session/clearUserRuntimeState";
import {
  resumePendingLogout,
  wipeDeviceCredentials,
  type DeviceCredentialSnapshot,
} from "@/session/deviceLogoutCore";
import { useAuthStore } from "@/stores";

async function loadCredentialSnapshot(): Promise<DeviceCredentialSnapshot> {
  const registry = await loadClinicRegistry();
  const customerIds = new Set<string>();

  for (const id of Object.keys(registry.clinics)) {
    const canonical = canonicalCustomerId(id);
    if (canonical) {
      customerIds.add(canonical);
    }
  }

  const activeCustomerId = canonicalCustomerId(
    useAuthStore.getState().customerId,
  );
  if (activeCustomerId) {
    customerIds.add(activeCustomerId);
  }

  const clinicTokens: Record<string, string | null> = {};
  for (const customerId of customerIds) {
    clinicTokens[customerId] = await readClinicRefreshToken(customerId);
  }

  return {
    customerIds: [...customerIds],
    clinicTokens,
    activeToken: useAuthStore.getState().refreshToken,
    storedActiveToken: await readStoredRefreshToken(),
  };
}

export async function wipeStoredDeviceCredentials(): Promise<void> {
  await withSessionWriteLock(() =>
    wipeDeviceCredentials({
      loadSnapshot: loadCredentialSnapshot,
      revoke: revokeRefreshTokenBestEffort,
      clearClinicToken: clearClinicRefreshToken,
      clearActiveSession: () => clearSessionWithinLock(),
    }),
  );
}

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
