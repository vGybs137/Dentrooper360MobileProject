import type { QueryClient } from "@tanstack/react-query";

import { ApiError } from "@/core/api";
import {
  clinicDatabaseManager,
  loadClinicRegistry,
  markClinicPendingRemoval,
  waitForClinicSyncIdle,
} from "@/core/database";
import {
  clearAllSecurityState,
  clearClinicCredentials,
  clearSession,
  getOrCreateDeviceId,
  hasActiveProviderSession,
  persistClinicRefreshToken,
  readClinicRefreshToken,
  revokeRefreshTokenBestEffort,
  useAuthStore,
} from "@/core/security";
import {
  hasUnsyncedChanges,
  startConnectivitySync,
  startPeriodicSync,
  stopConnectivitySync,
  stopPeriodicSync,
  synchronize,
} from "@/core/sync";
import { sameCustomerId } from "@/shared";

import { activateClinicFromStoredRefresh } from "./activateClinicFromStoredRefresh";
import { issueDeviceAccessToken } from "./api/issueDeviceAccessToken";
import { unpairClinic } from "./api/unpairClinic";
import { RemoveClinicError } from "./RemoveClinicError";
import { useClinicSwitchStore } from "./state/clinicSwitchStore";

export type RemoveClinicResult = {
  /**
   * True when the removed clinic was active and no other clinic session was
   * restored (caller should leave the authenticated app shell).
   */
  clearedActiveSession: boolean;
  /** Set when another clinic on this device was activated after remove. */
  switchedToCustomerId: string | null;
};

export type RemoveClinicOptions = {
  queryClient?: QueryClient;
};

type RemainingClinicCandidate = {
  customerId: string;
  lastOpenedAt: string | null;
};

function sortRemainingByRecent(
  clinics: RemainingClinicCandidate[],
): RemainingClinicCandidate[] {
  return [...clinics].sort((a, b) => {
    const aAt = a.lastOpenedAt ? Date.parse(a.lastOpenedAt) : 0;
    const bAt = b.lastOpenedAt ? Date.parse(b.lastOpenedAt) : 0;
    const aTime = Number.isFinite(aAt) ? aAt : 0;
    const bTime = Number.isFinite(bAt) ? bAt : 0;
    return bTime - aTime;
  });
}

async function pickNextClinic(
  removedCustomerId: string,
): Promise<{
  withSession: string | null;
  forLogin: string | null;
}> {
  const registry = await loadClinicRegistry();
  const remaining = sortRemainingByRecent(
    Object.values(registry.clinics)
      .filter(
        (entry) =>
          entry.pendingRemoval !== true &&
          !sameCustomerId(entry.customerId, removedCustomerId),
      )
      .map((entry) => ({
        customerId: entry.customerId,
        lastOpenedAt: entry.lastOpenedAt,
      })),
  );

  if (remaining.length === 0) {
    return { withSession: null, forLogin: null };
  }

  for (const clinic of remaining) {
    const refresh = await readClinicRefreshToken(clinic.customerId);
    if (refresh) {
      return { withSession: clinic.customerId, forLogin: clinic.customerId };
    }
  }

  return {
    withSession: remaining[0]?.customerId ?? null,
    forLogin: remaining[0]?.customerId ?? null,
  };
}

async function mintInactiveUnpairCredentials(
  customerId: string,
  storedRefresh: string | null,
): Promise<{ accessToken: string | null; refreshToken: string | null }> {
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  try {
    const minted = await issueDeviceAccessToken(storedRefresh, {
      customerId,
      capturedEpoch,
    });
    const saved = await persistClinicRefreshToken(
      customerId,
      minted.refreshToken,
      capturedEpoch,
    );
    if (!saved) {
      await revokeRefreshTokenBestEffort(minted.refreshToken);
      throw new RemoveClinicError(
        "LOGOUT_IN_PROGRESS",
        "Sign-out is clearing device credentials.",
      );
    }
    return minted;
  } catch (error) {
    if (error instanceof RemoveClinicError) {
      throw error;
    }
    if (
      (error instanceof ApiError && (error.status === 401 || error.status === 404)) ||
      (error instanceof Error && error.name === "ClinicSwitchError")
    ) {
      return { accessToken: null, refreshToken: null };
    }
    throw error;
  }
}

function resetActiveClinicEpoch(): void {
  const auth = useAuthStore.getState();
  auth.beginLogout();
  auth.setCustomerId(null);
  auth.endLogout();
}

/**
 * Unpairs a clinic on the server, then wipes the local SQLite file.
 * Never opens a Watermelon sync after local destruction — file unlink only —
 * so server PHI is not tombstoned from a local wipe.
 */
export async function removeClinic(
  customerId: string,
  options: RemoveClinicOptions = {},
): Promise<RemoveClinicResult> {
  const normalized = customerId.trim();
  if (!normalized) {
    throw new RemoveClinicError("INVALID_CUSTOMER", "customerId is required.");
  }

  if (useAuthStore.getState().logoutInProgress) {
    throw new RemoveClinicError(
      "LOGOUT_IN_PROGRESS",
      "Sign-out is clearing device credentials.",
    );
  }

  await waitForClinicSyncIdle(normalized);

  const activeCustomerId = useAuthStore.getState().customerId;
  const isActive = Boolean(
    activeCustomerId && sameCustomerId(activeCustomerId, normalized),
  );

  if (isActive) {
    try {
      await synchronize(normalized);
    } catch {
      // Fall through to unsynced check; wipe still blocked if local changes remain.
    }
  }

  if (await hasUnsyncedChanges(normalized)) {
    throw new RemoveClinicError(
      "UNSYNCED_CHANGES",
      "Sync local changes before removing this clinic from the device.",
    );
  }

  const nextClinic = isActive ? await pickNextClinic(normalized) : null;

  const deviceId = await getOrCreateDeviceId();
  const refreshToken = useAuthStore.getState().refreshToken;
  const storedRefresh = isActive
    ? null
    : await readClinicRefreshToken(normalized);

  await markClinicPendingRemoval(normalized);
  stopPeriodicSync();
  stopConnectivitySync();

  const inactive = isActive
    ? { accessToken: null, refreshToken: null }
    : await mintInactiveUnpairCredentials(normalized, storedRefresh);

  if (isActive || inactive.accessToken) {
    try {
      await unpairClinic(
        {
          customerId: normalized,
          deviceId,
          refreshToken: isActive ? refreshToken : inactive.refreshToken,
        },
        inactive.accessToken,
      );
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) {
        // Already unpaired server-side — still wipe local.
      } else {
        throw error;
      }
    }
  }

  // File unlink only — do not call synchronize after this.
  await clinicDatabaseManager.deleteClinicData(normalized);
  await clearClinicCredentials(normalized);

  options.queryClient?.clear();

  if (!isActive) {
    const stillActive = useAuthStore.getState();
    if (stillActive.customerId && stillActive.accessToken && hasActiveProviderSession()) {
      startPeriodicSync(stillActive.customerId);
      startConnectivitySync(stillActive.customerId);
    }
    return { clearedActiveSession: false, switchedToCustomerId: null };
  }

  // Drop the unpaired clinic's session and advance sessionEpoch before handoff
  // so no in-flight refresh can re-vault under the removed customer id.
  await clearSession();
  resetActiveClinicEpoch();

  if (nextClinic?.withSession) {
    try {
      await activateClinicFromStoredRefresh({
        targetCustomerId: nextClinic.withSession,
        queryClient: options.queryClient,
      });
      return {
        clearedActiveSession: false,
        switchedToCustomerId: nextClinic.withSession,
      };
    } catch {
      useClinicSwitchStore.getState().clearError();
      // Fall through to login rebind / full clear below.
    }
  }

  if (nextClinic?.forLogin) {
    useAuthStore.getState().setCustomerId(nextClinic.forLogin);
    try {
      await clinicDatabaseManager.setActive(nextClinic.forLogin);
    } catch {
      // Login can still target the rebound clinic id even if open fails here.
    }
    return { clearedActiveSession: true, switchedToCustomerId: null };
  }

  await clearAllSecurityState();
  return { clearedActiveSession: true, switchedToCustomerId: null };
}
