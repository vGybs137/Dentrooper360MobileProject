import * as SecureStore from "expo-secure-store";

import { PROVIDER_REVOCATION_PENDING_KEY } from "./credentialVault.constants";
import { getItem } from "./getItem";
import type { PendingProviderRevocation } from "./pendingProviderRevocation.types";
import type { SecureStorageOptions } from "./secureStorage.types";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

export async function readPendingProviderRevocations(): Promise<
  PendingProviderRevocation[]
> {
  const raw = await getItem(PROVIDER_REVOCATION_PENDING_KEY, DEVICE_ONLY_OPTIONS);
  if (!raw) {
    return [];
  }

  try {
    const parsed = JSON.parse(raw) as unknown;
    if (!Array.isArray(parsed)) {
      return [];
    }

    return parsed.flatMap((item) => {
      if (
        !item ||
        typeof item !== "object" ||
        typeof (item as PendingProviderRevocation).customerId !== "string" ||
        typeof (item as PendingProviderRevocation).providerId !== "string" ||
        typeof (item as PendingProviderRevocation).token !== "string"
      ) {
        return [];
      }

      const record = item as PendingProviderRevocation;
      const operatorId =
        typeof record.operatorId === "string" ? record.operatorId.trim() : "";
      if (!record.customerId.trim() || !record.providerId.trim() || !record.token.trim()) {
        return [];
      }

      return [
        {
          customerId: record.customerId.trim(),
          providerId: record.providerId.trim(),
          operatorId,
          token: record.token.trim(),
        },
      ];
    });
  } catch {
    return [];
  }
}
