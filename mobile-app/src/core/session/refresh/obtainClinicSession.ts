import { httpClient } from "@/core/api";
import { AUTH_REFRESH_PATH, type AuthSession } from "@/core/security";

import { exchangeRecoveryCredential } from "../api/exchangeRecoveryCredential";
import type { WireAuthSession } from "../authWire.types";
import { ClinicSwitchError } from "../ClinicSwitchError";
import { mapAuthSession } from "../mapAuthSession";
import { sessionMessagesBinding } from "../sessionMessagesBinding";
import { runRefreshWithRecovery } from "./runRefreshWithRecovery";

export type ObtainedClinicSession = {
  session: AuthSession;
  rotatedRecoveryToken: string | null;
};

/**
 * Obtains a device session for a paired clinic from its vaulted refresh token,
 * falling back to 365-day registration recovery when the 30-day device session
 * expired naturally (or its expired refresh token was already cleared).
 */
export async function obtainClinicSession(input: {
  customerId: string;
  refreshToken: string | null;
  deviceId: string;
}): Promise<ObtainedClinicSession> {
  if (!input.refreshToken) {
    const recovered = await exchangeRecoveryCredential({
      customerId: input.customerId,
      deviceId: input.deviceId,
    });
    if (!recovered) {
      throw new ClinicSwitchError(
        sessionMessagesBinding.get().clinicSessionRequired(),
      );
    }
    return {
      session: recovered.session,
      rotatedRecoveryToken: recovered.recoveryToken,
    };
  }

  const refreshToken = input.refreshToken;
  return runRefreshWithRecovery<ObtainedClinicSession>({
    refresh: async () => {
      const response = await httpClient.post<WireAuthSession>(
        AUTH_REFRESH_PATH,
        { refresh_token: refreshToken, device_id: input.deviceId },
        { skipAuth: true },
      );
      return {
        session: mapAuthSession(response.data),
        rotatedRecoveryToken: null,
      };
    },
    recover: async () => {
      const recovered = await exchangeRecoveryCredential({
        customerId: input.customerId,
        deviceId: input.deviceId,
      });
      return recovered
        ? {
            session: recovered.session,
            rotatedRecoveryToken: recovered.recoveryToken,
          }
        : null;
    },
  });
}
