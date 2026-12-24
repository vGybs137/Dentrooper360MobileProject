import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { ACTIVE_PROVIDER_SESSION_PREFIX } from "./credentialVault.constants";
import { getItem } from "./getItem";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

/** Deletes the clinic's active provider session record and its active marker. */
export async function clearProviderSession(customerId: string): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const activeKey = `${ACTIVE_PROVIDER_SESSION_PREFIX}${id}`;
  const key = await getItem(activeKey, DEVICE_ONLY_OPTIONS);
  if (key) {
    await setItem(key, null);
  }
  await setItem(activeKey, null);
}
