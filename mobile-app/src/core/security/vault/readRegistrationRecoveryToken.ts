import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { REGISTRATION_RECOVERY_PREFIX } from "./credentialVault.constants";
import { getItem } from "./getItem";
import type { SecureStorageOptions } from "./secureStorage.types";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

export async function readRegistrationRecoveryToken(
  customerId: string,
): Promise<string | null> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }
  return getItem(`${REGISTRATION_RECOVERY_PREFIX}${id}`, DEVICE_ONLY_OPTIONS);
}
