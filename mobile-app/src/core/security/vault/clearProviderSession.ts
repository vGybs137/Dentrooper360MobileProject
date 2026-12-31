import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";

import { ACTIVE_PROVIDER_SESSION_PREFIX } from "./credentialVault.constants";
import { getItem } from "./getItem";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";
import { toProviderSessionKey } from "./toProviderSessionKey";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

/** Deletes the active operator session record and its active marker. */
export async function clearProviderSession(customerId: string): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const operatorId =
    canonicalOperatorId(useProviderSessionStore.getState().session?.operatorId) ??
    canonicalOperatorId(useAuthStore.getState().user?.operatorId);
  const operatorKey = operatorId ? toProviderSessionKey(id, operatorId) : null;
  const activeKey = `${ACTIVE_PROVIDER_SESSION_PREFIX}${id}`;
  const pointer = await getItem(activeKey, DEVICE_ONLY_OPTIONS);
  if (operatorKey) {
    await setItem(operatorKey, null);
  }
  if (pointer && pointer !== operatorKey) {
    await setItem(pointer, null);
  }
  await setItem(activeKey, null);
}
