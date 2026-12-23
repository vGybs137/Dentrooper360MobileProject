import {
  authenticateDeviceOwner,
  canOfferBiometricLock,
  useAppLockStore,
} from "@/core/security";

import { sessionMessagesBinding } from "./sessionMessagesBinding";

/**
 * After a password login, ask once to use biometrics next time.
 * A cancel is remembered so the prompt does not repeat on every sign-in.
 */
export async function offerBiometricLogin(): Promise<void> {
  const store = useAppLockStore.getState();
  if (
    !store.hasHydrated ||
    store.biometricLoginEnabled ||
    store.biometricLoginDeclined
  ) {
    return;
  }

  if (!(await canOfferBiometricLock())) {
    store.setBiometricLoginDeclined(true);
    return;
  }

  const accepted = await authenticateDeviceOwner(
    sessionMessagesBinding.get().biometricEnablePrompt(),
  );
  if (accepted) {
    store.setBiometricLoginEnabled(true);
    return;
  }

  store.setBiometricLoginDeclined(true);
}
