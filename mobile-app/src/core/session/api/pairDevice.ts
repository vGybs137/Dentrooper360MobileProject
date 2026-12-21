import { httpClient } from "@/core/api";
import {
  clearClinicPendingRemoval,
  clinicDatabaseManager,
  getOrCreateClinicRegistryEntry,
} from "@/core/database";
import {
  AUTH_PAIR_PATH,
  CredentialWriteRejectedError,
  persistClinicRefreshToken,
  revokeRefreshTokenBestEffort,
  useAuthStore,
} from "@/core/security";

import { persistSession } from "../persistSession";
import type { PairRequest, PairResponse } from "../types";
import { mapPairResponse } from "./mapPairResponse";
import { mapPairSession } from "./mapPairSession";
import { toPairPayload } from "./toPairPayload";
import type { WirePairResponse } from "./wirePairResponse.types";

export async function pairDevice(
  request: PairRequest,
  options?: { activate?: boolean },
): Promise<PairResponse> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }
  const capturedEpoch = useAuthStore.getState().sessionEpoch;

  const response = await httpClient.post<WirePairResponse>(
    AUTH_PAIR_PATH,
    toPairPayload(request),
    { skipAuth: true },
  );

  const pairResponse = mapPairResponse(response.data);
  const deviceSession = mapPairSession(response.data);

  const activate = options?.activate !== false;
  if (activate) {
    await persistSession(deviceSession, pairResponse.customerId, {
      capturedEpoch,
    });
    await clinicDatabaseManager.ensureActive(pairResponse.customerId);
  } else {
    // Add-clinic: keep the active device session and vault this clinic's refresh token.
    await getOrCreateClinicRegistryEntry(pairResponse.customerId);
    const saved = await persistClinicRefreshToken(
      pairResponse.customerId,
      deviceSession.refreshToken,
      capturedEpoch,
    );
    if (!saved) {
      await revokeRefreshTokenBestEffort(deviceSession.refreshToken);
      throw new CredentialWriteRejectedError(deviceSession.refreshToken || null);
    }
  }

  await clearClinicPendingRemoval(pairResponse.customerId);

  return pairResponse;
}
