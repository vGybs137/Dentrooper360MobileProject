import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { useProviderSessionStore } from "../state/providerSessionStore";
import type { ProviderSession } from "../types";

import { ACTIVE_PROVIDER_SESSION_PREFIX } from "./credentialVault.constants";
import { getItem } from "./getItem";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";
import { toProviderSessionKey } from "./toProviderSessionKey";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

/**
 * Stores a provider session under its own clinic and provider key, then marks it
 * as the clinic's active provider. Refuses the write when provider logout started
 * or another provider transition happened after `capturedGeneration`.
 */
export async function persistProviderSession(
  session: ProviderSession,
  capturedGeneration: number,
): Promise<boolean> {
  const state = useProviderSessionStore.getState();
  if (state.logoutInProgress || state.generation !== capturedGeneration) {
    return false;
  }

  const customerId = canonicalCustomerId(session.customerId);
  const key = toProviderSessionKey(session.customerId, session.providerId);
  if (!customerId || !key || !session.token.trim()) {
    return false;
  }

  const activeKey = `${ACTIVE_PROVIDER_SESSION_PREFIX}${customerId}`;
  const record: ProviderSession = { ...session, customerId };
  await setItem(key, null);
  await setItem(key, JSON.stringify(record), DEVICE_ONLY_OPTIONS);
  await setItem(activeKey, key, DEVICE_ONLY_OPTIONS);

  const after = useProviderSessionStore.getState();
  if (!after.logoutInProgress && after.generation === capturedGeneration) {
    return true;
  }

  // Logout may have cleared the vault while these writes were pending.
  const storedRecord = await getItem(key, DEVICE_ONLY_OPTIONS);
  if (storedRecord === JSON.stringify(record)) {
    await setItem(key, null);
    if ((await getItem(activeKey, DEVICE_ONLY_OPTIONS)) === key) {
      await setItem(activeKey, null);
    }
  }
  return false;
}
