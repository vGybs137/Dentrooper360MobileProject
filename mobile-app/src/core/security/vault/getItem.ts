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

export async function getItem(
  key: string,
  options?: SecureStorageOptions,
): Promise<string | null> {
  if (Platform.OS !== "ios" && Platform.OS !== "android") {
    return sessionStorage.getItem(key);
  }

  return SecureStore.getItemAsync(key, toSecureStoreOptions(options));
}
