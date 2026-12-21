import { ApiError, httpClient } from "@/core/api";
import { readAccessTokenCustomerId } from "@/core/database";
import {
  AUTH_REFRESH_PATH,
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  hydrateAuthStore,
  useAuthStore,
  type AuthSession,
} from "@/core/security";

import type { WireAuthSession } from "../authWire.types";
import { mapAuthSession } from "../mapAuthSession";
import { persistSession } from "../persistSession";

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
    options?.capturedCustomerId !== undefined
      ? options.capturedCustomerId
      : readAccessTokenCustomerId(refreshToken);

  const deviceId = await getOrCreateDeviceId();

  const response = await httpClient.post<WireAuthSession>(
    AUTH_REFRESH_PATH,
    { refresh_token: refreshToken, device_id: deviceId },
    { skipAuth: true },
  );

  const session = mapAuthSession(response.data);
  return persistSession(session, undefined, {
    capturedCustomerId,
    capturedEpoch,
  });
}
