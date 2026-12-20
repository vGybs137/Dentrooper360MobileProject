import type { QueryClient } from "@tanstack/react-query";

import { switchClinicSession } from "@/api/functions/auth";
import { httpClient } from "@/api/httpClient";
import { AUTH_REFRESH_PATH } from "@/constants/auth";
import { isClinicSwitchEnabled } from "@/constants/multiClinicFlags";
import { clinicDatabaseManager } from "@/database/ClinicDatabaseManager";
import {
  synchronize,
  waitForClinicSyncIdle,
} from "@/database/synchronize";
import {
  mapAuthSession,
  persistSession,
  type WireAuthSession,
} from "@/helpers/auth/auth";
import {
  isRecyclingTokens,
  recycleTokens,
} from "@/helpers/auth/sessionRefresh";
import { canonicalCustomerId, sameCustomerId } from "@/helpers/auth/customerId";
import { getOrCreateDeviceId } from "@/helpers/auth/deviceId";
import { toDayKey, todayCalendarDate } from "@/helpers/schedule/calendar";
import { clearScheduleAppointmentsPrefetch } from "@/helpers/schedule/prefetchScheduleAppointments";
import { t } from "@/localization/i18n";
import { ApiError } from "@/types/api";
import {
  persistClinicRefreshToken,
  readClinicRefreshToken,
} from "@/security/vault/clinicRefreshTokenVault";
import { CredentialWriteRejectedError } from "@/session/deviceLogoutCore";
import { stopConnectivitySync } from "@/services/connectivitySync";
import { stopPeriodicSync } from "@/services/periodicSync";
import {
  hydrateActiveClinicSyncStatus,
  useAddAppointmentStore,
  useAddPatientStore,
  useAuthStore,
  useCalendarSelectionStore,
  useClinicSwitchStore,
} from "@/stores";
import type { AuthSession } from "@/types/auth";

export class ClinicSwitchError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "ClinicSwitchError";
  }
}

export type SwitchClinicOptions = {
  targetCustomerId: string;
  queryClient?: QueryClient;
  /** Skip post-switch sync (e.g. offline warm clinic). */
  skipSync?: boolean;
};

async function drainActiveClinic(activeCustomerId: string): Promise<void> {
  await waitForClinicSyncIdle(activeCustomerId);

  const unsynced =
    await clinicDatabaseManager.hasUnsyncedChanges(activeCustomerId);
  if (unsynced) {
    try {
      await synchronize(activeCustomerId);
    } catch {
      throw new ClinicSwitchError(t("settings:clinics.error.syncBeforeSwitch"));
    }

    const stillUnsynced =
      await clinicDatabaseManager.hasUnsyncedChanges(activeCustomerId);
    if (stillUnsynced) {
      throw new ClinicSwitchError(t("settings:clinics.error.stillPending"));
    }
  }

  await waitForClinicSyncIdle(activeCustomerId);
}

function tearDownClinicUi(queryClient?: QueryClient): void {
  useAddAppointmentStore.getState().dismissImmediately();
  useAddPatientStore.setState({
    isPresented: false,
    step: "essentials",
    editingPatientId: null,
  });
  useCalendarSelectionStore
    .getState()
    .setSelectedDayKey(toDayKey(todayCalendarDate()));
  clearScheduleAppointmentsPrefetch();
  queryClient?.clear();
}

async function waitForInFlightRefresh(): Promise<void> {
  if (!isRecyclingTokens()) {
    return;
  }

  try {
    await recycleTokens();
  } catch {
    // The handoff commits the target clinic. A failed refresh must not block it.
  }
}

async function finishClinicHandoff(
  targetId: string,
  session: AuthSession,
  queryClient: QueryClient | undefined,
  skipSync: boolean,
  capturedEpoch: number,
): Promise<{ shouldSync: boolean }> {
  const wasCold = await clinicDatabaseManager.wasColdBeforeOpen(targetId);
  if (wasCold && skipSync) {
    throw new ClinicSwitchError(t("settings:clinics.error.coldNeedsOnline"));
  }

  tearDownClinicUi(queryClient);
  await waitForInFlightRefresh();
  await persistSession(session, targetId, { capturedEpoch });
  await clinicDatabaseManager.setActive(targetId);
  await hydrateActiveClinicSyncStatus(targetId);

  return { shouldSync: wasCold || !skipSync };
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

/**
 * Activate a clinic from its stored refresh token without draining another clinic.
 * Used after the previous active clinic was removed (its DB is already gone).
 */
export async function activateClinicFromStoredRefresh({
  targetCustomerId,
  queryClient,
  skipSync = false,
}: SwitchClinicOptions): Promise<void> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new ClinicSwitchError(t("settings:clinics.switchErrorGeneric"));
  }
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  const targetId = canonicalCustomerId(targetCustomerId) ?? targetCustomerId;
  const switchUi = useClinicSwitchStore.getState();
  const targetRefresh = await readClinicRefreshToken(targetId);

  if (!targetRefresh) {
    throw new ClinicSwitchError(t("settings:clinics.error.sessionRequired"));
  }

  switchUi.beginSwitch();
  stopPeriodicSync();
  stopConnectivitySync();

  try {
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
        // Best-effort restore; surface the original error.
      }
    }

    const message =
      error instanceof ClinicSwitchError
        ? error.message
        : error instanceof CredentialWriteRejectedError
          ? t("settings:clinics.switchErrorGeneric")
          : error instanceof Error && error.message.trim()
            ? error.message
            : t("settings:clinics.switchErrorGeneric");
    switchUi.failSwitch(message);
    throw error;
  }
}

/**
 * Ordered clinic switch / account activate protocol.
 * The device session switches to a clinic this device is already paired to.
 * A clinic that is not paired falls back to its stored refresh token.
 * The provider for the new clinic is saved by a later login.
 */
export async function switchClinic({
  targetCustomerId,
  queryClient,
  skipSync = false,
}: SwitchClinicOptions): Promise<void> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new ClinicSwitchError(t("settings:clinics.switchErrorGeneric"));
  }
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  const targetId = canonicalCustomerId(targetCustomerId) ?? targetCustomerId;
  const store = useAuthStore.getState();
  const activeCustomerId = store.customerId;
  const refreshToken = store.refreshToken;
  const switchUi = useClinicSwitchStore.getState();

  if (!activeCustomerId) {
    throw new ClinicSwitchError(t("settings:clinics.error.noActive"));
  }

  if (!isClinicSwitchEnabled()) {
    throw new ClinicSwitchError(t("settings:clinics.error.disabled"));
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

    const message =
      error instanceof ClinicSwitchError
        ? error.message
        : error instanceof CredentialWriteRejectedError
          ? t("settings:clinics.switchErrorGeneric")
          : error instanceof Error && error.message.trim()
            ? error.message
            : t("settings:clinics.switchErrorGeneric");
    switchUi.failSwitch(message);
    throw error;
  }
}
