import * as SecureStore from "expo-secure-store";

import { PROVIDER_REVOCATION_PENDING_KEY } from "./credentialVault.constants";
import type { PendingProviderRevocation } from "./pendingProviderRevocation.types";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

export async function writePendingProviderRevocations(
  records: PendingProviderRevocation[],
): Promise<void> {
  if (records.length === 0) {
    await setItem(PROVIDER_REVOCATION_PENDING_KEY, null, DEVICE_ONLY_OPTIONS);
    return;
  }

  await setItem(
    PROVIDER_REVOCATION_PENDING_KEY,
    JSON.stringify(records),
    DEVICE_ONLY_OPTIONS,
  );
}
