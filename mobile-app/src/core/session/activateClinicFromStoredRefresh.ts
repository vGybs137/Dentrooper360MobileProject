import { httpClient } from "@/core/api";
import { clinicDatabaseManager } from "@/core/database";
import {
  AUTH_REFRESH_PATH,
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  readClinicRefreshToken,
  useAuthStore,
} from "@/core/security";
import {
  hydrateActiveClinicSyncStatus,
  stopConnectivitySync,
  stopPeriodicSync,
  synchronize,
} from "@/core/sync";
import { canonicalCustomerId } from "@/shared";

import type { WireAuthSession } from "./authWire.types";
import { ClinicSwitchError } from "./ClinicSwitchError";
import { finishClinicHandoff } from "./finishClinicHandoff";
import { mapAuthSession } from "./mapAuthSession";
import { sessionMessagesBinding } from "./sessionMessagesBinding";
import { useClinicSwitchStore } from "./state/clinicSwitchStore";
import type { SwitchClinicOptions } from "./switchClinic.types";

function formatActivationError(error: unknown): string {
  if (error instanceof ClinicSwitchError) return error.message;
  if (error instanceof CredentialWriteRejectedError) {
    return sessionMessagesBinding.get().clinicSwitchFailed();
  }
  if (error instanceof Error && error.message.trim()) return error.message;
  return sessionMessagesBinding.get().clinicSwitchFailed();
}

/**
 * Activate a clinic from its stored refresh token without draining another clinic.
 * Used after the previous active clinic was removed (its DB is already gone).
 */
export async function activateClinicFromStoredRefresh({
  targetCustomerId, queryClient, skipSync = false,
}: SwitchClinicOptions): Promise<void> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new ClinicSwitchError(sessionMessagesBinding.get().clinicSwitchFailed());
  }
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  const targetId = canonicalCustomerId(targetCustomerId) ?? targetCustomerId;
  const switchUi = useClinicSwitchStore.getState();
  const targetRefresh = await readClinicRefreshToken(targetId);
  if (!targetRefresh) {
    throw new ClinicSwitchError(sessionMessagesBinding.get().clinicSessionRequired());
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
    const { shouldSync } = await finishClinicHandoff(targetId, session, queryClient, skipSync, capturedEpoch);
    switchUi.endSwitch();
    if (shouldSync) await synchronize(targetId);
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
    switchUi.failSwitch(formatActivationError(error));
    throw error;
  }
}
