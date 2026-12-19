import { pairDevice as pairDeviceRequest } from "@/api/functions/auth";
import { clinicDatabaseManager } from "@/database/ClinicDatabaseManager";
import {
  clearClinicPendingRemoval,
  getOrCreateClinicRegistryEntry,
} from "@/database/ClinicRegistry";
import { persistSession } from "@/helpers/auth/auth";
import { CredentialWriteRejectedError } from "@/session/deviceLogoutCore";
import { useAuthStore } from "@/stores";
import type { PairRequest, PairResponse } from "@/types/auth";

export async function pairDevice(
  request: PairRequest,
  options?: { activate?: boolean },
): Promise<PairResponse> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }
  const capturedEpoch = useAuthStore.getState().sessionEpoch;

  const paired = await pairDeviceRequest(request);
  const { pairResponse, deviceSession } = paired;

  const activate = options?.activate !== false;
  if (activate) {
    await persistSession(deviceSession, pairResponse.customerId, {
      capturedEpoch,
    });
    await clinicDatabaseManager.ensureActive(pairResponse.customerId);
  } else {
    await getOrCreateClinicRegistryEntry(pairResponse.customerId);
    const { persistClinicRefreshToken } = await import(
      "@/security/vault/clinicRefreshTokenVault"
    );
    const saved = await persistClinicRefreshToken(
      pairResponse.customerId,
      deviceSession.refreshToken,
      capturedEpoch,
    );
    if (!saved) {
      const { revokeRefreshTokenBestEffort } = await import(
        "@/security/session/revokeRefreshToken"
      );
      await revokeRefreshTokenBestEffort(deviceSession.refreshToken);
      throw new CredentialWriteRejectedError(deviceSession.refreshToken || null);
    }
  }

  await clearClinicPendingRemoval(pairResponse.customerId);

  return pairResponse;
}
