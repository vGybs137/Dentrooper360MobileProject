import { AUTH_ERROR_CODES, hasApiErrorCode, httpClient } from "@/core/api";
import {
  AUTH_RECOVER_REGISTRATION_PATH,
  clearRegistrationRecoveryToken,
  readRegistrationRecoveryToken,
  type AuthSession,
} from "@/core/security";

import type { WireRecoverRegistrationResponse } from "../authWire.types";
import { mapAuthSession } from "../mapAuthSession";

const SPENT_RECOVERY_CODES: readonly string[] = [
  AUTH_ERROR_CODES.invalidRecoveryCredential,
  AUTH_ERROR_CODES.recoveryCredentialExpired,
  AUTH_ERROR_CODES.recoveryCredentialRevoked,
  AUTH_ERROR_CODES.recoveryCredentialReuseDetected,
];

export type ExchangedRecoverySession = {
  session: AuthSession;
  recoveryToken: string;
};

/**
 * Calls POST /api/auth/recover-registration without mutating the active store,
 * so callers can commit the new device session before persisting the rotated
 * recovery credential. Resolves null when no recovery token is vaulted.
 */
export async function exchangeRecoveryCredential(input: {
  customerId: string;
  deviceId: string;
}): Promise<ExchangedRecoverySession | null> {
  const recoveryToken = await readRegistrationRecoveryToken(input.customerId);
  if (!recoveryToken) {
    return null;
  }

  try {
    const response = await httpClient.post<WireRecoverRegistrationResponse>(
      AUTH_RECOVER_REGISTRATION_PATH,
      {
        customer_id: input.customerId,
        device_id: input.deviceId,
        recovery_token: recoveryToken,
      },
      { skipAuth: true },
    );

    return {
      session: mapAuthSession(response.data),
      recoveryToken: response.data.registration_recovery_token,
    };
  } catch (error) {
    if (hasApiErrorCode(error, SPENT_RECOVERY_CODES)) {
      await clearRegistrationRecoveryToken(input.customerId);
    }
    throw error;
  }
}
