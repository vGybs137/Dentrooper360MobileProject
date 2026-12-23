import { ApiError, httpClient } from "@/core/api";
import {
  AUTH_REFRESH_PATH,
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  useAuthStore,
} from "@/core/security";

import type { WireAuthSession } from "../authWire.types";
import { mapAuthSession } from "../mapAuthSession";

/**
 * Mints a device access token for a stored clinic refresh token without
 * writing the active session. Used to unpair a clinic that is not active.
 */
export async function issueDeviceAccessToken(refreshToken: string): Promise<{
  accessToken: string;
  refreshToken: string;
}> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const deviceId = await getOrCreateDeviceId();
  const response = await httpClient.post<WireAuthSession>(
    AUTH_REFRESH_PATH,
    { refresh_token: refreshToken, device_id: deviceId },
    { skipAuth: true },
  );
  const session = mapAuthSession(response.data);
  if (!session.accessToken) {
    throw new ApiError("No device access token was issued.", 401);
  }
  return {
    accessToken: session.accessToken,
    refreshToken: session.refreshToken || refreshToken,
  };
}
