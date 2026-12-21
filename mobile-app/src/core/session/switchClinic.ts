import type { QueryClient } from "@tanstack/react-query";

import { ApiError, httpClient } from "@/core/api";
import {
  clinicDatabaseManager,
  waitForClinicSyncIdle,
} from "@/core/database";
import {
  AUTH_REFRESH_PATH,
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  persistClinicRefreshToken,
  readClinicRefreshToken,
  useAuthStore,
} from "@/core/security";
import {
  hydrateActiveClinicSyncStatus,
  stopConnectivitySync,
  stopPeriodicSync,
  synchronize,
} from "@/core/sync";
import {
  canonicalCustomerId,
  isClinicSwitchEnabled,
  sameCustomerId,
} from "@/shared";

import { switchClinicSession } from "./api/switchClinicSession";
import type { WireAuthSession } from "./authWire.types";
import { ClinicSwitchError } from "./ClinicSwitchError";
import { finishClinicHandoff } from "./finishClinicHandoff";
import { mapAuthSession } from "./mapAuthSession";
import { sessionMessagesBinding } from "./sessionMessagesBinding";
import { useClinicSwitchStore } from "./state/clinicSwitchStore";
import type { SwitchClinicOptions } from "./switchClinic.types";

async function drainActiveClinic(activeCustomerId: string): Promise<void> {
  await waitForClinicSyncIdle(activeCustomerId);

  const unsynced =
    await clinicDatabaseManager.hasUnsyncedChanges(activeCustomerId);
  if (unsynced) {
    try {
      await synchronize(activeCustomerId);
    } catch {
      throw new ClinicSwitchError(
        sessionMessagesBinding.get().clinicSyncBeforeSwitch(),
      );
    }

    const stillUnsynced =
      await clinicDatabaseManager.hasUnsyncedChanges(activeCustomerId);
    if (stillUnsynced) {
      throw new ClinicSwitchError(
        sessionMessagesBinding.get().clinicStillPending(),
      );
    }
  }

  await waitForClinicSyncIdle(activeCustomerId);
}

/**
 * Restore a previously signed-in clinic using its stored refresh token
 * (separate account on this device).
 */
async function restoreClinicFromStoredRefresh(
  targetId: string,
  activeCustomerId: string,
  activeRefresh: string | null,
  queryClient: QueryClient | undefined,
  skipSync: boolean,
  capturedEpoch: number,
): Promise<{ restored: boolean; shouldSync: boolean }> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const targetRefresh = await readClinicRefreshToken(targetId);
  if (!targetRefresh) {
    return { restored: false, shouldSync: false };
  }

  if (activeCustomerId && activeRefresh) {
    const saved = await persistClinicRefreshToken(
      activeCustomerId,
      activeRefresh,
      capturedEpoch,
    );
    if (!saved) {
      throw new CredentialWriteRejectedError(null);
    }
  }

  await drainActiveClinic(activeCustomerId);

  const deviceId = await getOrCreateDeviceId();
  const response = await httpClient.post<WireAuthSession>(
    AUTH_REFRESH_PATH,
    { refresh_token: targetRefresh, device_id: deviceId },
    { skipAuth: true },
  );
  const session = mapAuthSession(response.data);
  const { shouldSync } = await finishClinicHandoff(
    targetId,
    session,
    queryClient,
    skipSync,
    capturedEpoch,
  );
  return { restored: true, shouldSync };
}

function formatClinicSwitchFailure(error: unknown): string {
  if (error instanceof ClinicSwitchError) {
    return error.message;
  }
  if (error instanceof CredentialWriteRejectedError) {
    return sessionMessagesBinding.get().clinicSwitchFailed();
  }
  if (error instanceof Error && error.message.trim()) {
    return error.message;
  }
  return sessionMessagesBinding.get().clinicSwitchFailed();
}

/**
 * Ordered clinic switch / account activate protocol.
 */
export async function switchClinic({
  targetCustomerId,
  queryClient,
  skipSync = false,
}: SwitchClinicOptions): Promise<void> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new ClinicSwitchError(
      sessionMessagesBinding.get().clinicSwitchFailed(),
    );
  }
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  const targetId = canonicalCustomerId(targetCustomerId) ?? targetCustomerId;
  const store = useAuthStore.getState();
  const activeCustomerId = store.customerId;
  const refreshToken = store.refreshToken;
  const switchUi = useClinicSwitchStore.getState();

  if (!activeCustomerId) {
    throw new ClinicSwitchError(sessionMessagesBinding.get().clinicNoActive());
  }

  if (!isClinicSwitchEnabled()) {
    throw new ClinicSwitchError(
      sessionMessagesBinding.get().clinicSwitchDisabled(),
    );
  }

  if (sameCustomerId(activeCustomerId, targetId)) {
    await clinicDatabaseManager.ensureActive(targetId);
    return;
  }

  switchUi.beginSwitch();
  stopPeriodicSync();
  stopConnectivitySync();

  try {
    await drainActiveClinic(activeCustomerId);
    const deviceId = await getOrCreateDeviceId();
    let shouldSync = false;

    try {
      const session = await switchClinicSession({
        customerId: targetId,
        deviceId,
      });
      ({ shouldSync } = await finishClinicHandoff(
        targetId,
        session,
        queryClient,
        skipSync,
        capturedEpoch,
      ));
    } catch (error) {
      if (error instanceof CredentialWriteRejectedError) {
        throw error;
      }
      if (!(error instanceof ApiError) || error.status !== 401) {
        throw error;
      }

      const restored = await restoreClinicFromStoredRefresh(
        targetId,
        activeCustomerId,
        refreshToken,
        queryClient,
        skipSync,
        capturedEpoch,
      );
      if (!restored.restored) {
        throw error;
      }
      shouldSync = restored.shouldSync;
    }

    // Drop the overlay before sync so the new clinic UI can settle immediately.
    switchUi.endSwitch();

    if (shouldSync) {
      await synchronize(targetId);
    }
  } catch (error) {
    const fallbackCustomerId = useAuthStore.getState().customerId;
    if (fallbackCustomerId) {
      try {
        await clinicDatabaseManager.ensureActive(fallbackCustomerId);
        await hydrateActiveClinicSyncStatus(fallbackCustomerId);
      } catch {
        // Best-effort restore; surface the original switch error.
      }
    }

    switchUi.failSwitch(formatClinicSwitchFailure(error));
    throw error;
  }
}
