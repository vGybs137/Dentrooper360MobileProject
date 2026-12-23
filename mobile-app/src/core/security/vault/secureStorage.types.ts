import type * as SecureStore from "expo-secure-store";

export type SecureStorageOptions = {
  /** iOS keychain accessibility; ignored on Android/web. */
  keychainAccessible?: SecureStore.KeychainAccessibilityConstant;
};
