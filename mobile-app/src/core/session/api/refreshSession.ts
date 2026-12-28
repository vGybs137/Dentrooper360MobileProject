import { ApiError, httpClient } from "@/core/api";
import {
  AUTH_REFRESH_PATH,
  clearClinicRefreshToken,
  clearProviderSession,
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  hydrateAuthStore,
  shouldDiscardStaleRefresh,
  useAuthStore,
  type AuthSession,
} from "@/core/security";

import type { WireAuthSession } from "../authWire.types";
import { mapAuthSession } from "../mapAuthSession";
import { persistSession } from "../persistSession";
import { isTerminalRefreshFailure } from "../refresh/refreshFailure";
import { runRefreshWithRecovery } from "../refresh/runRefreshWithRecovery";
import { recoverRegistration } from "./recoverRegistration";

async function clearStaleClinicVault(customerId: string): Promise<never> {
  await clearClinicRefreshToken(customerId);
  await clearProviderSession(customerId);
  throw new CredentialWriteRejectedError(null);
}

/**
 * Rotates the active clinic's device refresh token. The clinic and session
 * generation are captured before the request so a response that arrives after
 * a clinic handoff or logout cannot overwrite newer credentials. An expired
 * device session is recovered with the registration recovery token.
 */
export async function refreshSession(options?: {
  refreshToken?: string;
  capturedCustomerId?: string | null;
}): Promise<AuthSession> {
  await hydrateAuthStore();
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const refreshToken =
    options?.refreshToken ?? useAuthStore.getState().refreshToken;
  if (!refreshToken) {
    throw new ApiError("No refresh token is stored.", 401);
  }

  const capturedCustomerId =
    options?.capturedCustomerId ?? useAuthStore.getState().customerId;
  const deviceId = await getOrCreateDeviceId();

  try {
    return await runRefreshWithRecovery({
      refresh: async () => {
        const response = await httpClient.post<WireAuthSession>(
          AUTH_REFRESH_PATH,
          { refresh_token: refreshToken, device_id: deviceId },
          { skipAuth: true },
        );
        return persistSession(mapAuthSession(response.data), undefined, {
          capturedCustomerId,
          capturedEpoch,
        });
      },
      recover: () =>
        capturedCustomerId
          ? recoverRegistration({ customerId: capturedCustomerId, capturedEpoch })
          : Promise.resolve(null),
    });
  } catch (error) {
    if (
      capturedCustomerId &&
      isTerminalRefreshFailure(error) &&
      shouldDiscardStaleRefresh(useAuthStore.getState().customerId, capturedCustomerId)
    ) {
      return clearStaleClinicVault(capturedCustomerId);
    }
    throw error;
  }
}
