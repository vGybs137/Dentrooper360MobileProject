import {
  archiveRegistrationRecoveryToken,
  CredentialWriteRejectedError,
  getOrCreateDeviceId,
  persistRegistrationRecoveryToken,
  type AuthSession,
} from "@/core/security";

import { persistSession } from "../persistSession";
import { exchangeRecoveryCredential } from "./exchangeRecoveryCredential";

/**
 * Restores an expired (not revoked) device session with the clinic's registration
 * recovery token. Resolves null when no recovery token is stored. The rotated
 * refresh token is stored before the rotated recovery token.
 */
export async function recoverRegistration(input: {
  customerId: string;
  capturedEpoch: number;
}): Promise<AuthSession | null> {
  const deviceId = await getOrCreateDeviceId();
  const exchanged = await exchangeRecoveryCredential({
    customerId: input.customerId,
    deviceId,
  });
  if (!exchanged) {
    return null;
  }

  try {
    const session = await persistSession(exchanged.session, input.customerId, {
      capturedCustomerId: input.customerId,
      capturedEpoch: input.capturedEpoch,
    });
    await persistRegistrationRecoveryToken(
      input.customerId,
      exchanged.recoveryToken,
      input.capturedEpoch,
    );
    return session;
  } catch (error) {
    if (
      error instanceof CredentialWriteRejectedError &&
      error.refreshToken === null &&
      exchanged.recoveryToken
    ) {
      await archiveRegistrationRecoveryToken(
        input.customerId,
        exchanged.recoveryToken,
      );
    }
    throw error;
  }
}
