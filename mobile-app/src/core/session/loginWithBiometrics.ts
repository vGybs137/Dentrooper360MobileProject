import {
  authenticateDeviceOwner,
  canOfferBiometricLock,
  hasActiveProviderSession,
  markAppUnlocked,
  useAuthStore,
} from "@/core/security";

import { restoreSavedSession } from "./refresh/restoreSavedSession";
import { runBiometricLogin, type BiometricLoginResult } from "./runBiometricLogin";
import { sessionMessagesBinding } from "./sessionMessagesBinding";

export type { BiometricLoginResult } from "./runBiometricLogin";

/**
 * Fingerprint / Face ID gate, then restore of the provider and device session
 * already stored on this device. A successful prompt also clears app lock so
 * cold start does not ask twice. Cancelling does not clear any credential.
 */
export function loginWithBiometrics(): Promise<BiometricLoginResult> {
  return runBiometricLogin({
    canOffer: canOfferBiometricLock,
    hasStoredProvider: () => {
      const state = useAuthStore.getState();
      return Boolean(state.user && state.customerId && state.hasRefreshCredential);
    },
    authenticate: () =>
      authenticateDeviceOwner(sessionMessagesBinding.get().biometricPrompt()),
    restore: restoreSavedSession,
    hasActiveProviderSession,
    markUnlocked: markAppUnlocked,
  });
}
