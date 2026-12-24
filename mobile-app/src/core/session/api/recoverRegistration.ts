import { AUTH_ERROR_CODES, hasApiErrorCode, httpClient } from "@/core/api";
import {
  AUTH_RECOVER_REGISTRATION_PATH,
  clearRegistrationRecoveryToken,
  getOrCreateDeviceId,
  persistRegistrationRecoveryToken,
  readRegistrationRecoveryToken,
  type AuthSession,
} from "@/core/security";

import type { WireRecoverRegistrationResponse } from "../authWire.types";
import { mapAuthSession } from "../mapAuthSession";
import { persistSession } from "../persistSession";

const SPENT_RECOVERY_CODES: readonly string[] = [
  AUTH_ERROR_CODES.invalidRecoveryCredential,
  AUTH_ERROR_CODES.recoveryCredentialExpired,
  AUTH_ERROR_CODES.recoveryCredentialRevoked,
  AUTH_ERROR_CODES.recoveryCredentialReuseDetected,
];

/**
 * Restores an expired (not revoked) device session with the clinic's registration
 * recovery token. Resolves null when no recovery token is stored. The rotated
 * refresh token is stored before the rotated recovery token.
 */
export async function recoverRegistration(input: {
  customerId: string;
  capturedEpoch: number;
}): Promise<AuthSession | null> {
  const recoveryToken = await readRegistrationRecoveryToken(input.customerId);
  if (!recoveryToken) {
    return null;
  }

  const deviceId = await getOrCreateDeviceId();
  let data: WireRecoverRegistrationResponse;
  try {
    const response = await httpClient.post<WireRecoverRegistrationResponse>(
      AUTH_RECOVER_REGISTRATION_PATH,
      {
        customer_id: input.customerId,
        device_id: deviceId,
        recovery_token: recoveryToken,
      },
      { skipAuth: true },
    );
    data = response.data;
  } catch (error) {
    if (hasApiErrorCode(error, SPENT_RECOVERY_CODES)) {
      await clearRegistrationRecoveryToken(input.customerId);
    }
    throw error;
  }

  const session = await persistSession(mapAuthSession(data), input.customerId, {
    capturedCustomerId: input.customerId,
    capturedEpoch: input.capturedEpoch,
  });
  await persistRegistrationRecoveryToken(
    input.customerId,
    data.registration_recovery_token,
    input.capturedEpoch,
  );
  return session;
}
