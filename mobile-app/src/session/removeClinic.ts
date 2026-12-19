import type { QueryClient } from "@tanstack/react-query";

import { issueDeviceAccessToken, unpairClinic } from "@/api/functions/auth";
import {
  loadClinicRegistry,
  markClinicPendingRemoval,
} from "@/database/ClinicRegistry";
import { clinicDatabaseManager } from "@/database/ClinicDatabaseManager";
import { waitForClinicSyncIdle } from "@/database/clinicSyncLock";
import { hasUnsyncedChanges, synchronize } from "@/database/synchronize";
import { sameCustomerId } from "@/helpers/auth/customerId";
import { getOrCreateDeviceId } from "@/helpers/auth/deviceId";
import { withSessionRefreshLock } from "@/helpers/auth/sessionRefresh";
import { revokeRefreshTokenBestEffort } from "@/security/session/revokeRefreshToken";
import {
  clearClinicRefreshToken,
  persistClinicRefreshToken,
  readClinicRefreshToken,
} from "@/security/vault/clinicRefreshTokenVault";
import {
  startConnectivitySync,
  stopConnectivitySync,
} from "@/services/connectivitySync";
import { startPeriodicSync, stopPeriodicSync } from "@/services/periodicSync";
import { CredentialWriteRejectedError } from "@/session/deviceLogoutCore";
import { activateClinicFromStoredRefresh } from "@/session/switchClinic";
import { useAuthStore } from "@/stores";
import { ApiError } from "@/types/api";

export class RemoveClinicError extends Error {
  readonly code: string;

  constructor(code: string, message: string) {
    super(message);
    this.name = "RemoveClinicError";
    this.code = code;
  }
}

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

  return { withSession: null, forLogin: remaining[0]?.customerId ?? null };
}

/**
 * Unpairs a clinic on the server, then wipes the local SQLite file.
 * Never opens a Watermelon sync after local destruction — file unlink only —
 * so server PHI is not tombstoned from a local wipe.
 *
 * When the active clinic is removed and another clinic remains on device,
 * restores that clinic's session (or rebinds login to it). Otherwise clears
 * pairing so login cannot target the unpaired clinic.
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

  let inactiveAccessToken: string | null = null;
  let inactiveRefreshToken: string | null = null;
  if (!isActive && storedRefresh) {
    const capturedEpoch = useAuthStore.getState().sessionEpoch;
    try {
      if (useAuthStore.getState().logoutInProgress) {
        throw new CredentialWriteRejectedError(null);
      }
      const minted = await withSessionRefreshLock(() =>
        issueDeviceAccessToken(storedRefresh),
      );
      inactiveAccessToken = minted.accessToken;
      inactiveRefreshToken = minted.refreshToken;
      const saved = await persistClinicRefreshToken(
        normalized,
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
    } catch (error) {
      if (
        error instanceof ApiError &&
        (error.status === 401 || error.status === 404)
      ) {
        inactiveAccessToken = null;
      } else {
        throw error;
      }
    }
  }

  if (isActive || inactiveAccessToken) {
    try {
      await unpairClinic(
        {
          customerId: normalized,
          deviceId,
          refreshToken: isActive ? refreshToken : inactiveRefreshToken,
        },
        inactiveAccessToken,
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
  await clearClinicRefreshToken(normalized);

  options.queryClient?.clear();

  if (!isActive) {
    const stillActive = useAuthStore.getState();
    if (stillActive.customerId && stillActive.accessToken && stillActive.user) {
      startPeriodicSync(stillActive.customerId);
      startConnectivitySync(stillActive.customerId);
    }
    return { clearedActiveSession: false, switchedToCustomerId: null };
  }

  const { clearSession, clearAllSecurityState } = await import(
    "@/security/session/sessionVault"
  );

  // Drop the unpaired clinic's session before handoff so persistSession cannot
  // re-vault its refresh token under the removed customer id.
  await clearSession();
  useAuthStore.getState().setCustomerId(null);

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
      const { useClinicSwitchStore } = await import("@/stores");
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

/**
 * Finishes clinic wipes that were interrupted after the pending flag was set.
 * Inactive rows run first so an active-clinic handoff does not restore one of them.
 */
export async function resumePendingClinicRemovals(options: {
  queryClient?: QueryClient;
} = {}): Promise<void> {
  const registry = await loadClinicRegistry();
  const activeCustomerId = useAuthStore.getState().customerId;
  const pending = Object.values(registry.clinics)
    .filter((entry) => entry.pendingRemoval === true)
    .sort((a, b) => {
      const aActive = sameCustomerId(a.customerId, activeCustomerId) ? 1 : 0;
      const bActive = sameCustomerId(b.customerId, activeCustomerId) ? 1 : 0;
      return aActive - bActive;
    });

  for (const entry of pending) {
    try {
      await removeClinic(entry.customerId, options);
    } catch {
      // Leave pendingRemoval set so the next launch retries.
    }
  }
}
