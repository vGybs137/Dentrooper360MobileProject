import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId, sameCustomerId } from "@/shared";

import type { ProviderSession } from "../types";

import { ACTIVE_PROVIDER_SESSION_PREFIX } from "./credentialVault.constants";
import { getItem } from "./getItem";
import type { SecureStorageOptions } from "./secureStorage.types";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

function parseRecord(raw: string): ProviderSession | null {
  try {
    const value = JSON.parse(raw) as Partial<ProviderSession>;
    if (
      typeof value.token !== "string" ||
      !value.token.trim() ||
      typeof value.providerId !== "string" ||
      typeof value.customerId !== "string"
    ) {
      return null;
    }
    return {
      token: value.token,
      providerId: value.providerId,
      customerId: value.customerId,
      expiresAt: typeof value.expiresAt === "string" ? value.expiresAt : null,
      absoluteExpiresAt:
        typeof value.absoluteExpiresAt === "string" ? value.absoluteExpiresAt : null,
    };
  } catch {
    return null;
  }
}

/** Reads the clinic's active provider session from the vault. Does not call the network. */
export async function readProviderSession(
  customerId: string,
): Promise<ProviderSession | null> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }

  const key = await getItem(`${ACTIVE_PROVIDER_SESSION_PREFIX}${id}`, DEVICE_ONLY_OPTIONS);
  if (!key) {
    return null;
  }

  const raw = await getItem(key, DEVICE_ONLY_OPTIONS);
  const record = raw ? parseRecord(raw) : null;
  return record && sameCustomerId(record.customerId, id) ? record : null;
}
