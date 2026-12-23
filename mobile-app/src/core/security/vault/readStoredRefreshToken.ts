import * as SecureStore from "expo-secure-store";

import { getItem } from "./getItem";
import {
  AUTH_REFRESH_TOKEN_KEY,
  WRAPPED_REFRESH_PREFIX,
} from "./refreshTokenVault.constants";
import type { SecureStorageOptions } from "./secureStorage.types";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

export async function readStoredRefreshToken(): Promise<string | null> {
  const value = await getItem(AUTH_REFRESH_TOKEN_KEY, DEVICE_ONLY_OPTIONS);
  if (!value || value.startsWith(WRAPPED_REFRESH_PREFIX)) {
    return null;
  }

  return value;
}
