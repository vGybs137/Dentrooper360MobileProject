import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { getItem } from "./getItem";
import { CLINIC_REFRESH_PREFIX } from "./refreshTokenVault.constants";
import type { SecureStorageOptions } from "./secureStorage.types";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

export async function readClinicRefreshToken(
  customerId: string,
): Promise<string | null> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }
  return getItem(`${CLINIC_REFRESH_PREFIX}${id}`, DEVICE_ONLY_OPTIONS);
}
