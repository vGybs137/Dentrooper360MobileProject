import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { canCommitCredentialWrite } from "../session/canCommitCredentialWrite";
import { useAuthStore } from "../state/authStore";

import { REGISTRATION_RECOVERY_PREFIX } from "./credentialVault.constants";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

/** Stores the clinic registration recovery token under the device session generation guard. */
export async function persistRegistrationRecoveryToken(
  customerId: string,
  token: string,
  capturedEpoch: number,
): Promise<boolean> {
  if (!canCommitCredentialWrite(useAuthStore.getState(), capturedEpoch)) {
    return false;
  }

  const id = canonicalCustomerId(customerId);
  if (!id || !token.trim()) {
    return true;
  }
  const key = `${REGISTRATION_RECOVERY_PREFIX}${id}`;
  await setItem(key, null);
  await setItem(key, token, DEVICE_ONLY_OPTIONS);
  return true;
}
