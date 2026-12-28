import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { CLINIC_REFRESH_PREFIX } from "./refreshTokenVault.constants";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

/**
 * Writes a rotated refresh token into one clinic's vault after a stale write.
 * The active session epoch is not required, because the captured generation may
 * already have ended while this clinic is still registered.
 */
export async function archiveClinicRefreshToken(
  customerId: string,
  token: string,
): Promise<boolean> {
  const id = canonicalCustomerId(customerId);
  if (!id || !token.trim()) {
    return false;
  }

  const key = `${CLINIC_REFRESH_PREFIX}${id}`;
  await setItem(key, null);
  await setItem(key, token, DEVICE_ONLY_OPTIONS);
  return true;
}
