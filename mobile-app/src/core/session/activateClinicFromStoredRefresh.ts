import { clinicDatabaseManager } from "@/core/database";
import {
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  persistRegistrationRecoveryToken,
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

import { ClinicSwitchError } from "./ClinicSwitchError";
import { finishClinicHandoff } from "./finishClinicHandoff";
import { obtainClinicSession } from "./refresh/obtainClinicSession";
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

  switchUi.beginSwitch();
  stopPeriodicSync();
  stopConnectivitySync();

  try {
    const deviceId = await getOrCreateDeviceId();
    const obtained = await obtainClinicSession({
      customerId: targetId,
      refreshToken: targetRefresh,
      deviceId,
    });
    const { shouldSync } = await finishClinicHandoff(
      targetId,
      obtained.session,
      queryClient,
      skipSync,
      capturedEpoch,
    );
    if (obtained.rotatedRecoveryToken) {
      await persistRegistrationRecoveryToken(
        targetId,
        obtained.rotatedRecoveryToken,
        capturedEpoch,
      );
    }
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
