import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId, canonicalOperatorId, sameCustomerId } from "@/shared";

import { useAuthStore } from "../state/authStore";
import type { ProviderSession } from "../types";

import { ACTIVE_PROVIDER_SESSION_PREFIX } from "./credentialVault.constants";
import { getItem } from "./getItem";
import type { SecureStorageOptions } from "./secureStorage.types";
import { toProviderSessionKey } from "./toProviderSessionKey";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

function parseRecord(raw: string): ProviderSession | null {
  try {
    const value = JSON.parse(raw) as Partial<ProviderSession>;
    const operatorId = canonicalOperatorId(value.operatorId);
    if (
      typeof value.token !== "string" ||
      !value.token.trim() ||
      typeof value.providerId !== "string" ||
      typeof value.customerId !== "string" ||
      !operatorId
    ) {
      return null;
    }
    return {
      token: value.token,
      providerId: value.providerId,
      operatorId,
      customerId: value.customerId,
      expiresAt: typeof value.expiresAt === "string" ? value.expiresAt : null,
      absoluteExpiresAt:
        typeof value.absoluteExpiresAt === "string" ? value.absoluteExpiresAt : null,
    };
  } catch {
    return null;
  }
}

/** Reads the clinic's operator session from the vault. Does not call the network. */
export async function readProviderSession(
  customerId: string,
  operatorId?: string | null,
): Promise<ProviderSession | null> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }

  const resolvedOperatorId = canonicalOperatorId(operatorId);
  const keyed = resolvedOperatorId
    ? toProviderSessionKey(id, resolvedOperatorId)
    : null;
  const pointer = await getItem(
    `${ACTIVE_PROVIDER_SESSION_PREFIX}${id}`,
    DEVICE_ONLY_OPTIONS,
  );
  const auth = useAuthStore.getState();
  const savedOperatorId =
    sameCustomerId(auth.customerId, id)
      ? canonicalOperatorId(auth.user?.operatorId)
      : null;
  const savedKey = savedOperatorId
    ? toProviderSessionKey(id, savedOperatorId)
    : null;
  const key = keyed ?? savedKey ?? pointer;
  if (!key) {
    return null;
  }

  const raw = await getItem(key, DEVICE_ONLY_OPTIONS);
  const record = raw ? parseRecord(raw) : null;
  if (!record || !sameCustomerId(record.customerId, id)) {
    return null;
  }
  if (resolvedOperatorId && record.operatorId !== resolvedOperatorId) {
    return null;
  }
  return record;
}
