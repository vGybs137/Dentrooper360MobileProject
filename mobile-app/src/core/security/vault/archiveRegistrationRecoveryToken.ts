import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { REGISTRATION_RECOVERY_PREFIX } from "./credentialVault.constants";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

/**
 * Writes a rotated registration recovery token into one clinic's vault after a
 * stale recovery. The active session epoch is not required.
 */
export async function archiveRegistrationRecoveryToken(
  customerId: string,
  token: string,
): Promise<boolean> {
  const id = canonicalCustomerId(customerId);
  if (!id || !token.trim()) {
    return false;
  }

  const key = `${REGISTRATION_RECOVERY_PREFIX}${id}`;
  await setItem(key, null);
  await setItem(key, token, DEVICE_ONLY_OPTIONS);
  return true;
}
