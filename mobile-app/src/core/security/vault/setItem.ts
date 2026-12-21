import * as SecureStore from "expo-secure-store";
import { Platform } from "react-native";

import type { SecureStorageOptions } from "./secureStorage.types";

function toSecureStoreOptions(
  options?: SecureStorageOptions,
): SecureStore.SecureStoreOptions | undefined {
  if (!options) {
    return undefined;
  }

  return {
    keychainAccessible: options.keychainAccessible,
  };
}

export async function setItem(
  key: string,
  value: string | null,
  options?: SecureStorageOptions,
): Promise<void> {
  const isNative = Platform.OS === "ios" || Platform.OS === "android";

  if (value === null) {
    if (!isNative) {
      sessionStorage.removeItem(key);
      return;
    }

    await SecureStore.deleteItemAsync(key, toSecureStoreOptions(options));
    return;
  }

  if (!isNative) {
    sessionStorage.setItem(key, value);
    return;
  }

  await SecureStore.setItemAsync(key, value, toSecureStoreOptions(options));
}
