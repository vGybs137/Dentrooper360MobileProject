import { ApiError, httpClient } from "@/core/api";
import {
  AUTH_REFRESH_PATH,
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  persistRegistrationRecoveryToken,
  useAuthStore,
} from "@/core/security";

import type { WireAuthSession } from "../authWire.types";
import { mapAuthSession } from "../mapAuthSession";
import { obtainClinicSession } from "../refresh/obtainClinicSession";

/**
 * Mints a device access token for a stored clinic refresh token without
 * writing the active session. Used to unpair a clinic that is not active.
 */
export async function issueDeviceAccessToken(
  refreshToken: string | null,
  options?: { customerId?: string; capturedEpoch?: number },
): Promise<{
  accessToken: string;
  refreshToken: string;
}> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const deviceId = await getOrCreateDeviceId();
  if (options?.customerId) {
    const obtained = await obtainClinicSession({
      customerId: options.customerId,
      refreshToken,
      deviceId,
    });
    if (!obtained.session.accessToken) {
      throw new ApiError("No device access token was issued.", 401);
    }
    if (obtained.rotatedRecoveryToken) {
      await persistRegistrationRecoveryToken(
        options.customerId,
        obtained.rotatedRecoveryToken,
        options.capturedEpoch ?? useAuthStore.getState().sessionEpoch,
      );
    }
    return {
      accessToken: obtained.session.accessToken,
      refreshToken: obtained.session.refreshToken || refreshToken || "",
    };
  }

  if (!refreshToken) {
    throw new ApiError("No refresh token is stored.", 401);
  }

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
