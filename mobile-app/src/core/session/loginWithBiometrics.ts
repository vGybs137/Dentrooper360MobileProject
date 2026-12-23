import {
  authenticateDeviceOwner,
  canOfferBiometricLock,
  markAppUnlocked,
  type AuthSession,
} from "@/core/security";

import { restoreSavedSession } from "./refresh/restoreSavedSession";
import { sessionMessagesBinding } from "./sessionMessagesBinding";

export type BiometricLoginResult =
  | { status: "signed_in"; session: AuthSession }
  | { status: "cancelled" }
  | { status: "unavailable" }
  | { status: "no_session" };

/**
 * Fingerprint / Face ID gate, then the existing device-only session restore.
 * A successful prompt also clears app lock so cold start does not ask twice.
 * Cancelling does not clear the refresh token.
 */
export async function loginWithBiometrics(): Promise<BiometricLoginResult> {
  if (!(await canOfferBiometricLock())) {
    return { status: "unavailable" };
  }

  const unlocked = await authenticateDeviceOwner(
    sessionMessagesBinding.get().biometricPrompt(),
  );
  if (!unlocked) {
    return { status: "cancelled" };
  }

  const session = await restoreSavedSession();
  if (!session) {
    return { status: "no_session" };
  }

  markAppUnlocked();
  return { status: "signed_in", session };
}
